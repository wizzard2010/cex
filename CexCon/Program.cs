using System.ComponentModel.DataAnnotations;
using System.Xml;

namespace CexCon
{
    internal class Program
    {
        static string filePath = @"Castle Excellent (Japan).nes";
        static void Main(string[] args)
        {
            try
            {
                var reader = new NesFileReader();
                reader.ReadNesFile(filePath); // Замените на путь к вашему файлу
                reader.PrintInfo();

                var mapUnpacker = new MapUnpacker(reader);
                var roomNumber = 0x48;
                for (int i = 1; i<= 100; i++)
                {
                    roomNumber = i;
                    mapUnpacker = new MapUnpacker(reader);
                    var levelData = mapUnpacker.Unpack(roomNumber);
                    var attr = mapUnpacker.load_attr();
                    mapUnpacker.load_pal();
                    var nameTable = mapUnpacker.GetNameTableData(levelData);
                    mapUnpacker.ReadAllSprites(roomNumber);
                     SpriteToBmpConverter.SaveToFile($"room{roomNumber}.bmp", reader.ChrBanks[0], nameTable, mapUnpacker.Attributes, mapUnpacker.Background, mapUnpacker.Foreground, mapUnpacker.Sprites);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }

            Console.ReadKey();
        }

        private static void DisplayAttributes(byte[] attr)
        {
            System.Diagnostics.Debug.WriteLine(new string(' ', 80));
            var i = 0;
            foreach (var b in attr)
            {
                System.Diagnostics.Debug.Write($"{b.ToString("X2")} ");
                i++;
                if (i % 16 == 0)
                    System.Diagnostics.Debug.WriteLine("");
            }
        }

        private static void DisplayNameTableData(byte[] nameTable)
        {
            System.Diagnostics.Debug.WriteLine(new string(' ', 80));
            var i = 0;
            foreach (var b in nameTable)
            {
                System.Diagnostics.Debug.Write($"{b.ToString("X2")} ");
                i++;
                if (i % 40 == 0)
                    System.Diagnostics.Debug.WriteLine("");
            }
        }

        private static void DisplayLevelData(byte[] levelData)
        {
            var i = 0;
            foreach(var b in levelData)
            {
                Console.Write($"{b.ToString("X2")} ");
                i++;
                if(i % 20 == 0)
                    Console.WriteLine();
            }
        }
    }
}
