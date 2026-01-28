using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;

namespace CexCon
{
    public struct NesHeader
    {
        public byte Magic0, Magic1, Magic2, Magic3;     // 'N','E','S',0x1A
        public byte PrgRomBanks;                        // PRG-ROM размер (в 16KB)
        public byte ChrRomBanks;                        // CHR-ROM размер (в 8KB)
        public byte Flags6;                             // Флаги 6
        public byte Flags7;                             // Флаги 7
        public byte MappingRom;                         // Маппер ROM
        public byte Flags9;                             // Флаги 9
        public byte Flags10;                            // Флаги 10
        public byte Padding0, Padding1, Padding2, Padding3, Padding4, Padding5; // Заполнители
    }

    public class NesFileReader
    {
        private byte[] headerData;
        private List<byte[]> prgBanks;
        private List<byte[]> chrBanks;
        private NesHeader header;
        private List<byte> prg;

        public NesHeader Header => header;
        public List<byte[]> PrgBanks => prgBanks;
        public List<byte[]> ChrBanks => chrBanks;
        public List<byte> Prg => prg;

        public void ReadNesFile(string filePath)
        {
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            using (var reader = new BinaryReader(stream))
            {
                // Чтение заголовка (16 байт)
                headerData = reader.ReadBytes(16);

                if (headerData.Length != 16 ||
                    headerData[0] != 'N' || headerData[1] != 'E' ||
                    headerData[2] != 'S' || headerData[3] != 0x1A)
                {
                    throw new InvalidDataException("Неверный формат файла NES");
                }

                // Парсинг заголовка
                ParseHeader();
                var pos = stream.Position;

                // Чтение PRG-ROM банков
                int prgSize = header.PrgRomBanks * 16384; // 16KB на банк

                prg = new List<byte>();
                prg.AddRange(reader.ReadBytes(prgSize));

                stream.Position = pos;

                prgBanks = new List<byte[]>();

                for (int i = 0; i < header.PrgRomBanks; i++)
                {
                    byte[] bank = reader.ReadBytes(16384);
                    prgBanks.Add(bank);
                }

                // Чтение CHR-ROM банков (графика)
                int chrSize = header.ChrRomBanks * 8192; // 8KB на банк
                chrBanks = new List<byte[]>();

                for (int i = 0; i < header.ChrRomBanks; i++)
                {
                    byte[] bank = reader.ReadBytes(8192);
                    chrBanks.Add(bank);
                }
            }
        }

        private void ParseHeader()
        {
            header = new NesHeader
            {
                Magic0 = headerData[0],
                Magic1 = headerData[1],
                Magic2 = headerData[2],
                Magic3 = headerData[3],
                PrgRomBanks = headerData[4],
                ChrRomBanks = headerData[5],
                Flags6 = headerData[6],
                Flags7 = headerData[7],
                MappingRom = (byte)((headerData[6] >> 4) | (headerData[7] & 0xF0)),
                Flags9 = headerData[8],
                Flags10 = headerData[9],
                Padding0 = headerData[10],
                Padding1 = headerData[11],
                Padding2 = headerData[12],
                Padding3 = headerData[13],
                Padding4 = headerData[14],
                Padding5 = headerData[15]
            };
        }

        public void PrintInfo()
        {
            Console.WriteLine("=== NES Файл информация ===");
            Console.WriteLine($"PRG-ROM банков: {header.PrgRomBanks}");
            Console.WriteLine($"CHR-ROM банков: {header.ChrRomBanks}");
            Console.WriteLine($"Маппер: {header.MappingRom}");
            Console.WriteLine($"PRG банки: {prgBanks.Count}");
            Console.WriteLine($"CHR банки: {chrBanks.Count}");
            Console.WriteLine();

            Console.WriteLine("PRG банки:");
            for (int i = 0; i < prgBanks.Count; i++)
            {
                Console.WriteLine($"  Банк {i}: {prgBanks[i].Length} байт");
            }

            Console.WriteLine("\nCHR банки (графика):");
            for (int i = 0; i < chrBanks.Count; i++)
            {
                Console.WriteLine($"  Банк {i}: {chrBanks[i].Length} байт");
            }
        }
    }
}
