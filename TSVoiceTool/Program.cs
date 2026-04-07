using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TSVoiceTool
{
    internal class Program
    {
        static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("TSVoiceTool - by ly (2025)");
                Console.WriteLine("");
                Console.WriteLine("Usage: TSVoiceTool.exe [.tsvoice/.htsvoice]");
                return;
            }
            if (args[0].Contains(".htsvoice"))
            {
                Encrypt(args[0]);
            }
            else
            {
                Decrypt(args[0]);
            }
        }
        static void Decrypt(string tsvoice)
        {
            DateTime startTime = DateTime.Now;
            string htsvoice = tsvoice.Replace(".tsvoice", ".htsvoice");
            using (BinaryReader reader = new BinaryReader(File.Open(tsvoice, FileMode.Open)))
            {
                int headerSize = BitConverter.ToInt32(reader.ReadBytes(4), 0);
                byte[] headerBytes = new byte[headerSize];
                headerBytes = reader.ReadBytes(headerSize);

                headerBytes = DecryptBytes(DescrambleBytes(headerBytes));

                var sizes = ParsePositions(Encoding.UTF8.GetString(headerBytes));
                List<byte[]> encryptedStreams = new List<byte[]>();
                foreach (int size in sizes)
                {
                    byte[] bytes = new byte[size];
                    bytes = reader.ReadBytes(size);
                    encryptedStreams.Add(bytes);
                }

                List<byte[]> HTS = new List<byte[]>();
                HTS.Add(headerBytes);
                foreach (byte[] encryptedStream in encryptedStreams)
                {
                    HTS.Add(DecryptBytes(DescrambleBytes(encryptedStream)));
                }

                File.WriteAllBytes(htsvoice, ConcatByteArrays(HTS));
            }

            var timeElapsed = DateTime.Now - startTime;
            Console.WriteLine($"{tsvoice} decrypted to {htsvoice}...");
            Console.WriteLine("Decryption done in " + timeElapsed.ToString("mm\\:ss"));
        }
        static void Encrypt(string htsvoice)
        {
            DateTime startTime = DateTime.Now;
            string tsvoice = htsvoice.Replace(".htsvoice", ".new.tsvoice");

            int headerSize = 0;
            using (FileStream fs = File.OpenRead(htsvoice))
            using (StreamReader reader = new StreamReader(fs))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    headerSize += Encoding.UTF8.GetByteCount(line) + 1; // +1 assumes \n
                    if (line == "[DATA]")
                        break;
                }
            }

            using (BinaryReader reader = new BinaryReader(File.Open(htsvoice, FileMode.Open)))
            {
                byte[] headerBytes = new byte[headerSize];
                headerBytes = reader.ReadBytes(headerSize);

                byte[] encryptedHeaderBytes = ScrambleBytes(EncryptBytes(headerBytes));

                var sizes = ParsePositions(Encoding.UTF8.GetString(headerBytes));
                List<byte[]> streams = new List<byte[]>();
                foreach (int size in sizes)
                {
                    byte[] bytes = new byte[size];
                    bytes = reader.ReadBytes(size);
                    streams.Add(bytes);
                }

                List<byte[]> HTS = new List<byte[]>();
                HTS.Add(BitConverter.GetBytes(headerSize));
                HTS.Add(encryptedHeaderBytes);
                foreach (byte[] stream in streams)
                {
                    HTS.Add(ScrambleBytes(EncryptBytes(stream)));
                }

                File.WriteAllBytes(tsvoice, ConcatByteArrays(HTS));
            }

            var timeElapsed = DateTime.Now - startTime;
            Console.WriteLine($"{htsvoice} encrypted to {tsvoice}...");
            Console.WriteLine("Encryption done in " + timeElapsed.ToString("mm\\:ss"));
        }
        public static List<int> ParsePositions(string header)
        {
            var split = header.Split(new string[] { "[POSITION]\n" }, StringSplitOptions.None)[1].Split(new string[] { "\n[DATA]" }, StringSplitOptions.None)[0];
            List<int> sizes = new List<int>();
            foreach (string line in split.Split('\n'))
            {
                var values1 = line.Split(':')[1].Split(',');
                foreach (var values2 in values1)
                {
                    var values = values2.Split('-');
                    sizes.Add((int.Parse(values[1]) - int.Parse(values[0])) + 1);
                }
            }
            return sizes;
        }
        public static byte[] DescrambleBytes(byte[] scrambledData)
        {
            int length = scrambledData.Length;
            byte[] data = new byte[length];
            for (int index = 0; index < length; index++)
            {
                int scrambledIndex = index;
                if ((index % 2) == 0)
                {
                    scrambledIndex = index / 2;
                }
                else
                {
                    int lastIndex = length - 1;
                    int backwardsIndex = index / 2;
                    scrambledIndex = lastIndex - backwardsIndex;
                }
                data[index] = scrambledData[scrambledIndex];
            }
            return data;
        }
        public static byte[] ScrambleBytes(byte[] data)
        {
            int length = data.Length;
            byte[] scrambledData = new byte[length];
            for (int index = 0; index < length; index++)
            {
                int scrambledIndex = index;
                if ((index % 2) == 0)
                {
                    scrambledIndex = index / 2;
                }
                else
                {
                    int lastIndex = length - 1;
                    int backwardsIndex = index / 2;
                    scrambledIndex = lastIndex - backwardsIndex;
                }
                scrambledData[scrambledIndex] = data[index];
            }
            return scrambledData;
        }
        public static byte[] DecryptBytes(byte[] encryptedData)
        {
            byte[] data = new byte[encryptedData.Length];
            for (int index = 0; index < encryptedData.Length; index++)
            {
                byte original = encryptedData[index];
                byte result = original;
                switch (index % 3)
                {
                    case 0:
                        //Rotate right by 4 bits
                        result = ROR(result, 4);
                        //Bitwise NOT
                        result = (byte)~result;
                        break;
                    case 1:
                        //Rotate right by 1 bit
                        result = ROR(result, 1);
                        //Rotate right by 4 bits
                        result = ROR(result, 4);
                        //Bitwise NOT
                        result = (byte)~result;
                        break;
                    case 2:
                        //Rotate left by 1 bit
                        result = ROL(result, 1);
                        //Rotate right by 4 bits
                        result = ROR(result, 4);
                        //Bitwise NOT
                        result = (byte)~result;
                        break;
                }
                data[index] = result;
            }
            return data;
        }
        public static byte[] EncryptBytes(byte[] encryptedData)
        {
            byte[] data = new byte[encryptedData.Length];
            for (int index = 0; index < encryptedData.Length; index++)
            {
                byte original = encryptedData[index];
                byte result = original;
                switch (index % 3)
                {
                    case 0:
                        //Bitwise NOT
                        result = (byte)~result;
                        //Rotate left by 4 bits
                        result = ROL(result, 4);
                        break;
                    case 1:
                        //Bitwise NOT
                        result = (byte)~result;
                        //Rotate left by 4 bits
                        result = ROL(result, 4);
                        //Rotate left by 1 bit
                        result = ROL(result, 1);
                        break;
                    case 2:
                        //Bitwise NOT
                        result = (byte)~result;
                        //Rotate left by 4 bits
                        result = ROL(result, 4);
                        //Rotate right by 1 bit
                        result = ROR(result, 1);
                        break;
                }
                data[index] = result;
            }
            return data;
        }
        public static byte ROL(uint num, int N1)
        {
            int N2 = 8 - N1;
            return (byte)((num << N1) | (num >> N2));
        }
        public static byte ROR(uint num, int N1)
        {
            int N2 = 8 - N1;
            return (byte)((num >> N1) | (num << N2));
        }
        public static byte[] ConcatByteArrays(List<byte[]> arrays)
        {
            int length = 0;
            foreach (byte[] array in arrays)
            {
                length += array.Length;
            }
            byte[] data = new byte[length];
            int offset = 0;
            foreach (byte[] array in arrays)
            {
                Buffer.BlockCopy(array, 0, data, offset, array.Length);
                offset += array.Length;
            }
            return data;
        }
    }
}