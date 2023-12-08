using IctSkCommon.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static DFSSvr.Model.LPRMetadata;

namespace DFSSvr.Model
{
    public class LPRData
    {
        public String CamName { set; get; }
        public String LPR_Image_Filename { set; get; }
        public String LPR_BackImage_Filename { set; get; }

        // Read Only
        public String Detect_Time
        {
            get
            {
                return IctSkUtils.EpochFromLong_millisec(MetaData.LPRTime).ToString("yyyy-MM-dd HH:mm:ss");
                // PC Local 시간으로 변경 한다.

            }
        }

        public String LPRCarNum
        {
            get
            {
                return MetaData.CarNum;
            }
        }
        
        public int Offset;

        public Byte[] StartCode = new Byte[2] { 0xFF, 0xCC };
        public Int16 Command;
        public Int32 DataSize;
        public Byte[] Data;
        public Byte[] EndCode = new Byte[2] { 0xDD, 0xFF };

        public LPRData()
        {
            Offset = 0;
        }

        public byte[] GetBytes()
        {
            byte[] data = new byte[DataSize + 8];
            int index = 0;
            Buffer.BlockCopy(StartCode, 0, data, index, 2); index += 2;
            Buffer.BlockCopy(BitConverter.GetBytes(Command), 0, data, index, 2); index += 2;
            Buffer.BlockCopy(BitConverter.GetBytes(DataSize), 0, data, index, 4); index += 4;
            Buffer.BlockCopy(Data, 0, data, index, DataSize - 2); index += (DataSize - 2);
            Buffer.BlockCopy(EndCode, 0, data, index, 2);

            return data;
        }

        public LPRMetadata MetaData = new LPRMetadata();
        public List<LPRChunk> ImageList = new List<LPRChunk>();

        public void DataParse(Byte[] data, int dataSize)
        {
            int i = 0;
            while (i < dataSize)
            {
                LPRChunk chunk = new LPRChunk();
                Buffer.BlockCopy(data, i, chunk.ChunkID, 0, 4);
                i += 4;
                chunk.ChunkSize = BitConverter.ToInt32(data, i);
                i += 4;
                chunk.ChunkData = new Byte[chunk.ChunkSize];
                Buffer.BlockCopy(data, i, chunk.ChunkData, 0, chunk.ChunkSize);
                i += chunk.ChunkSize;

                if (chunk.ChunkID[3] == 0x11)
                {
                    MetaData.Parse(chunk.ChunkData, chunk.ChunkSize);
                }
                else
                    ImageList.Add(chunk);
            }
        }


        public bool SaveBackImage()
        {
            if (LPR_BackImage_Filename == "")
                return false;

            if (ImageList.Count < 1)
                return false;

            if (ImageList[0].ChunkSize < 1 || ImageList[0].ChunkData == null)
                return false;

            SaveImage(LPR_BackImage_Filename, ImageList[0].ChunkData);

            return true;
        }

        public bool SaveImage()
        {
            if (LPR_Image_Filename == "")
                return false;

            if (ImageList.Count < 2)
                return false;

            if (ImageList[1].ChunkSize < 1 || ImageList[1].ChunkData == null)
                return false;

            SaveImage(LPR_Image_Filename, ImageList[1].ChunkData);

            return true;
        }

        private void SaveImage(String filePath, Byte[] data)
        {
            try
            {
                File.WriteAllBytes(filePath, data);
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine("SaveImage (Exception) ==> " + ex.Message);
                return;
            }
        }

        public String ToLogString()
        {
            String ret = "";

            ret += CamName + ",";
            ret += MetaData.ToLogString();
            return ret;
        }
    }

    public class LPRChunk
    {
        public Byte[] ChunkID = new Byte[4];
        public Int32 ChunkSize;
        public Byte[] ChunkData;
    }


    public class LPRMetadata
    {
        public String DevID;
        public Int64 LPRTime;
        public String CarNum;
        public Byte CarColor;
        public Byte CarNumColor;
        public Int16 CarSpeed;
        public Byte ResultImgNum;
        public Direction _Direction = Direction.Unknown;



        public void Parse(Byte[] data, int dataSize)
        {
            DevID = Encoding.Default.GetString(data, 0, 16);
            LPRTime = BitConverter.ToInt64(data, 16);
            CarNum = Encoding.UTF8.GetString(data, 24, 16);

            int nLast = CarNum.IndexOf('\0');
            if (nLast > 0)
            {
                CarNum = CarNum.Substring(0, nLast);
            }

            CarColor = data[40];
            CarNumColor = data[41];
            CarSpeed = BitConverter.ToInt16(data, 42);
            ResultImgNum = data[44];
            _Direction = (Direction)data[45];
        }

        public String ToLogString()
        {
            String ret = "";
            ret += DevID + ",";
            ret += IctSkUtils.EpochFromLong_millisec(LPRTime).ToString("yyyy-MM-dd HH:mm:ss") + ",";
            ret += CarNum + ",";
            ret += LPRColor.LColor[CarColor] + ",";
            ret += LPRColor.LColor[CarNumColor] + ",";
            ret += CarSpeed.ToString() + ",";
            return ret;
        }

        public enum Direction
        {
            Unknown = 0,
            In = 1,
            Out = 2
        }

        public class LPRColor
        {
            public static String[] LColor = {
                                          "Green",
                                          "White",
                                          "Yellow",
                                          "Orange",
                                          "Black",
                                          "Sliver",
                                          "Blue",
                                          "Red",
                                          "Royal",
                                          "Indigo",
                                          "Unknown"
                                      };
        }
    }

    public class RTSPLPRMetaData
    {
        public Direction _Direction = Direction.Unknown;
        public string Parent { get; set; }
        public string CamName { get; set; }
        public string LPRCarNum { get; set; }
        public Int16 CarSpeed { get; set; }
        public string LPRImagePath { get; set; }
        public string CarImagePath { get; set; }
        public String LPR_Image_Filename { set; get; }
        public String LPR_BackImage_Filename { set; get; }
        public List<LPRChunk> ImageList = new List<LPRChunk>();

        public bool SaveBackImage()
        {
            if (LPR_BackImage_Filename == "")
                return false;

            if (ImageList.Count < 1)
                return false;

            if (ImageList[0].ChunkSize < 1 || ImageList[0].ChunkData == null)
                return false;

            SaveImage(LPR_BackImage_Filename, ImageList[0].ChunkData);

            return true;
        }

        public bool SaveImage()
        {
            if (LPR_Image_Filename == "")
                return false;

            if (ImageList.Count < 2)
                return false;

            if (ImageList[1].ChunkSize < 1 || ImageList[1].ChunkData == null)
                return false;

            SaveImage(LPR_Image_Filename, ImageList[1].ChunkData);

            return true;
        }

        private void SaveImage(String filePath, Byte[] data)
        {
            try
            {
                File.WriteAllBytes(filePath, data);
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine("SaveImage (Exception) ==> " + ex.Message);
                return;
            }
        }
    }
}
