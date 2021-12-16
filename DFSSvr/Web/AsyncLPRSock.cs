using DFSSvr.Model;
using IctSkCommon.Utils;
using log4net;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr.Web
{
    public class AsyncLPRSock
    {
        private readonly ILog log = LogManager.GetLogger(typeof(AsyncLPRSock));

        public delegate void OnConnectEventHandler(AsyncLPRSock sender, bool connected);
        public event OnConnectEventHandler OnConnect;

        public delegate void OnSendEventHandler(AsyncLPRSock sender, int bytesSent);
        public event OnSendEventHandler OnSend;

        public delegate void OnReceiveEventHandler(LPRData receiveData);
        public event OnReceiveEventHandler OnReceive;

        public delegate void OnDisconnectEventHandler(AsyncLPRSock sender);
        public event OnDisconnectEventHandler OnDisconnect;

        // The port number for the remote device
        private int port = 3344;
        private string tcpServerIP = string.Empty;
        private Byte[] recvBuf;

        // The response from the remote device.
        private string response = string.Empty;

        private const int MaxBufferSize = 4 * 1024 * 1024;

        // Client socket define
        Socket client = null;

        public bool Connected
        {
            get
            {
                if (client != null)
                {
                    return client.Connected;
                }

                return false;
            }
        }

        public AsyncLPRSock(string serverIP, int nPort)
        {
            // Create a TCP/IP socket
            client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            tcpServerIP = serverIP;
            this.port = nPort;
            recvBuf = new Byte[MaxBufferSize];
        }

        public void Close()
        {
            if (client.Connected)
            {
                try
                {
                    client.Shutdown(SocketShutdown.Both);
                    client.Close();
                    client.Dispose();
                    client = null;

                    if (OnDisconnect != null)
                    {
                        OnDisconnect(this);
                    }
                }
                catch { }
                
            }
        }

        public void Connect()
        {
            // Establish the remote endpoint for the socket
            // The Ip of the
            // remote device is "192.168.0.12" for test...
            IPEndPoint remoteEP = new IPEndPoint(IPAddress.Parse(tcpServerIP), port);

            client.Blocking = false;

            // Connect to the remote endpoint
            client.BeginConnect(remoteEP, new AsyncCallback(ConnectCallback), client);

        }


        private void Receive(Socket client)
        {
            try
            {
                // Begin receiving the data from the remote device.
                client.BeginReceive(recvBuf, 0, recvBuf.Length, 0,
                    new AsyncCallback(ReceiveCallback), client);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }

        bool m_bIsRecvFirst = false;
        LPRData LprData = null;

        private void ReceiveCallback(IAsyncResult ar)
        {
            try
            {
                // Retrieve the state object and the client socket 
                // from the asynchronous state object.
                Socket client = (Socket)ar.AsyncState;

                // Read data from the remote device.
                int bytesRead = client.EndReceive(ar);
                int offset = 0;

                if (bytesRead > 0)
                {
                    if (recvBuf[0] == 0xFF && recvBuf[1] == 0xCC)
                    {
                        LprData = new LPRData();
                        offset += 2;
                        LprData.Command = BitConverter.ToInt16(recvBuf, offset);
                        offset += 2;
                        LprData.DataSize = BitConverter.ToInt32(recvBuf, offset);
                        offset += 4;

                        m_bIsRecvFirst = true;

                        if (LprData.DataSize <= (bytesRead - 8))
                        {
                            LprData.Data = new Byte[LprData.DataSize - 2];
                            Buffer.BlockCopy(recvBuf, offset, LprData.Data, 0, LprData.DataSize - 2);
                            Buffer.BlockCopy(recvBuf, offset, LprData.EndCode, 0, 2);
                            offset += LprData.DataSize;

                            if (OnReceive != null)
                            {
                                OnReceive(LprData);
                                LprData = null;
                            }

                            if (offset < bytesRead)
                            {
                                LogFile.WriteLog("----> OverFlow !!!!!!");
                            }
                        }
                        else if (LprData.DataSize > bytesRead)
                        {
                            if (LprData.Data == null)
                                LprData.Data = new Byte[LprData.DataSize];

                            Buffer.BlockCopy(recvBuf, offset, LprData.Data, 0, bytesRead - 8);
                            LprData.Offset = bytesRead - 8;
                        }
                    }
                    else if (m_bIsRecvFirst && LprData != null)
                    {
                        if (LprData.Data == null)
                            LprData.Data = new Byte[LprData.DataSize];

                        int remain = LprData.DataSize - LprData.Offset;
                        if (remain > bytesRead)
                        {
                            Buffer.BlockCopy(recvBuf, 0, LprData.Data, LprData.Offset, bytesRead);
                            LprData.Offset += bytesRead;
                        }
                        else if (remain <= bytesRead)
                        {
                            Buffer.BlockCopy(recvBuf, 0, LprData.Data, LprData.Offset, remain - 2);
                            LprData.Offset += remain - 2;

                            if (LprData.Offset == LprData.DataSize - 2)
                            {
                                OnReceive(LprData);
                                LprData = null;
                            }

                            /*
                            if(remain > LprData.DataSize)
                            {
                                Debug.WriteLine("OverFlow !!!");
                            }*/
                        }

                    }

                }
                Receive(client);

            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }

        public void SendString(string data)
        {
            // Convert the string data to byte data using ASCII encoding.
            byte[] byteData = Encoding.UTF8.GetBytes(data);

            // Begin sending the data to the remote device.
            client.BeginSend(byteData, 0, byteData.Length, 0,
                new AsyncCallback(SendCallback), client);
        }

        public void SendData(byte[] byteData, int nLen)
        {
            // Begin sending the data to the remote device.
            client.BeginSend(byteData, 0, nLen, 0,
                new AsyncCallback(SendCallback), client);
        }

        private void SendCallback(IAsyncResult ar)
        {
            try
            {
                // Retrieve the socket from the state object.
                Socket client = (Socket)ar.AsyncState;

                // Complete sending the data to the remote device.
                int bytesSent = client.EndSend(ar);

                if (OnSend != null)
                {
                    OnSend(this, bytesSent);
                }

            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }

        public void ConnectCallback(IAsyncResult ar)
        {
            try
            {
                // Retrieve the socket from the state object
                Socket client = ar.AsyncState as Socket;

                // Complete the connection
                client.EndConnect(ar);


                if (Connected)
                    Receive(client);


                if (OnConnect != null)
                {
                    OnConnect(this, Connected);
                }


            }
            catch (SocketException se)
            {
                Console.WriteLine("ConnectCallback [SocketException] Error : {0} ", se.Message.ToString());
            }
            catch (Exception ex)
            {
                Console.Write("ConnectCallback [Exception] Error : {0} ", ex.Message.ToString());
            }
        }

        public bool Login(String id, String pwd)
        {
            if (Connected)
            {
                JObject obj = new JObject();

                obj.Add("id", id);
                obj.Add("password", pwd);

                String strData = obj.ToString();

                LPRData cmd = new LPRData();

                cmd.Command = 1;

                cmd.DataSize = strData.Length + 2;
                cmd.Data = new Byte[strData.Length];
                Buffer.BlockCopy(Encoding.Default.GetBytes(strData), 0, cmd.Data, 0, cmd.DataSize - 2);
                Byte[] sendData = cmd.GetBytes();

                int nLen = 0;

                try
                {
                    nLen = client.Send(sendData, sendData.Length, 0);
                }
                catch (Exception e)
                {
                    LogFile.WriteLog(e.Message);

                    if (OnDisconnect != null)
                    {
                        OnDisconnect(this);
                    }

                    return false;
                }

                if (nLen > 0)
                    return true;
            }
            return false;
        }
    }
}
