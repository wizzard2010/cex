using System;
using System.IO;

class BmpCombiner
{
    private const int SOURCE_WIDTH = 320;
    private const int SOURCE_HEIGHT = 160;
    private const int SOURCES_PER_ROW = 10;
    private const int SOURCES_PER_COLUMN = 10;
    private const int DEST_WIDTH = SOURCE_WIDTH * SOURCES_PER_ROW;    // 3200
    private const int DEST_HEIGHT = SOURCE_HEIGHT * SOURCES_PER_COLUMN; // 1600

    public static void CombineBmpFiles(string outputPath, string inputPattern)
    {
        // Рассчитываем размеры строк с выравниванием
        int sourceRowSize = ((SOURCE_WIDTH + 3) / 4) * 4;
        int destRowSize = ((DEST_WIDTH + 3) / 4) * 4;

        // Размер палитры для 256 цветов
        int paletteSize = 256 * 4;

        // Читаем палитру из первого файла
        byte[] palette = null;
        using (FileStream firstFile = File.OpenRead(string.Format(inputPattern, 1)))
        {
            byte[] headers = new byte[54];
            firstFile.Read(headers, 0, 54);

            // Читаем палитру (начинается сразу после 54-байтового заголовка)
            palette = new byte[paletteSize];
            firstFile.Seek(54, SeekOrigin.Begin);
            firstFile.Read(palette, 0, paletteSize);
        }

        // Создаем массив для выходного изображения в формате BMP (снизу вверх)
        byte[] destImageData = new byte[DEST_HEIGHT * destRowSize];

        // Обрабатываем все файлы
        for (int fileIndex = 1; fileIndex <= 100; fileIndex++)
        {
            string fileName = string.Format(inputPattern, fileIndex);

            if (!File.Exists(fileName))
            {
                Console.WriteLine($"Файл {fileName} не найден!");
                continue;
            }

            // Вычисляем позицию в сетке 10x10
            // room1-room10 будут в ВЕРХНЕЙ строке выходного BMP
            // room91-room100 будут в НИЖНЕЙ строке выходного BMP
            int gridCol = (fileIndex - 1) % SOURCES_PER_ROW;
            int gridRow = (fileIndex - 1) / SOURCES_PER_ROW;

            // Координаты в выходном BMP (снизу вверх)
            // Выходной BMP: строка 0 - самая нижняя, строка 1599 - самая верхняя
            // Мы хотим: room1-room10 в верхней строке (gridRow = 0)
            int destStartX = gridCol * SOURCE_WIDTH;
            int destStartY = gridRow * SOURCE_HEIGHT; // Прямой порядок!

            using (FileStream sourceFile = File.OpenRead(fileName))
            {
                byte[] headers = new byte[54];
                sourceFile.Read(headers, 0, 54);

                // Получаем смещение до данных
                uint dataOffset = BitConverter.ToUInt32(headers, 10);
                sourceFile.Seek(dataOffset, SeekOrigin.Begin);

                // Читаем данные изображения
                byte[] sourceImageData = new byte[sourceRowSize * SOURCE_HEIGHT];
                sourceFile.Read(sourceImageData, 0, sourceImageData.Length);

                // Копируем данные в выходной массив с ПЕРЕВОРОТОМ
                // Исходные BMP хранятся снизу вверх, но мы хотим видеть их правильно
                for (int srcY = 0; srcY < SOURCE_HEIGHT; srcY++)
                {
                    // В исходном BMP: строка 0 - самая нижняя, строка 159 - самая верхняя
                    // Мы переворачиваем: берем строки в обратном порядке
                    int sourceRowIndex = (/*SOURCE_HEIGHT - 1 - */srcY) * sourceRowSize;

                    // Выходной BMP: строка 0 - самая нижняя
                    // Нам нужно: room1 в верхней части, поэтому используем обратный порядок для Y
                    int destY = destStartY + srcY;
                    int destRowIndex = destY * destRowSize + destStartX;

                    // Копируем строку (только значимые данные, без padding)
                    for (int x = 0; x < SOURCE_WIDTH; x++)
                    {
                        destImageData[destRowIndex + x] = sourceImageData[sourceRowIndex + x];
                    }
                }
            }

            Console.WriteLine($"Обработан файл: {fileName} -> позиция [{gridCol}, {gridRow}]");
        }

        // Теперь ПЕРЕВОРАЧИВАЕМ ВСЕ выходное изображение для BMP формата
        // Потому что BMP хранит снизу вверх, а мы собрали изображение сверху вниз
        byte[] flippedImageData = new byte[destImageData.Length];
        for (int y = 0; y < DEST_HEIGHT; y++)
        {
            int sourceRowIndex = y * destRowSize;
            int destRowIndex = (DEST_HEIGHT - 1 - y) * destRowSize;
            Buffer.BlockCopy(destImageData, sourceRowIndex,
                           flippedImageData, destRowIndex, destRowSize);
        }

        // Создаем заголовки BMP
        uint fileSize = 54 + (uint)paletteSize + (uint)(destRowSize * DEST_HEIGHT);

        // Записываем файл
        using (FileStream outputFile = File.Create(outputPath))
        using (BinaryWriter writer = new BinaryWriter(outputFile))
        {
            // BITMAPFILEHEADER (14 байт)
            writer.Write((ushort)0x4D42); // BM
            writer.Write(fileSize);
            writer.Write((ushort)0);
            writer.Write((ushort)0);
            writer.Write((uint)(54 + paletteSize)); // Offset to pixel data

            // BITMAPINFOHEADER (40 байт)
            writer.Write((uint)40); // Size of this header
            writer.Write(DEST_WIDTH);
            writer.Write(DEST_HEIGHT); // Положительное значение = снизу вверх
            writer.Write((ushort)1); // Planes
            writer.Write((ushort)8); // Bits per pixel
            writer.Write((uint)0); // Compression
            writer.Write((uint)(destRowSize * DEST_HEIGHT)); // Image size
            writer.Write((int)0); // XPelsPerMeter
            writer.Write((int)0); // YPelsPerMeter
            writer.Write((uint)256); // Colors used
            writer.Write((uint)256); // Colors important

            // Палитра
            writer.Write(palette);

            // Данные изображения (перевернутые для BMP формата)
            writer.Write(flippedImageData);
        }

        Console.WriteLine($"\nФайл создан: {outputPath}");
        Console.WriteLine($"Размер: {DEST_WIDTH}x{DEST_HEIGHT} пикселей");
        Console.WriteLine($"Формат: 8-bit (256 цветов)");
        Console.WriteLine($"Расположение:");
        Console.WriteLine($"  room1-room10: ВЕРХНИЙ ряд");
        Console.WriteLine($"  room91-room100: НИЖНИЙ ряд");
    }
    /*
    static void Main(string[] args)
    {
        try
        {
            string outputPath = "combined.bmp";
            string inputPattern = "room{0}.bmp";

            Console.WriteLine("Объединение BMP файлов...");
            Console.WriteLine("Каждый файл будет перевернут (исправлена ориентация BMP)");
            Console.WriteLine("Расположение в сетке 10x10");
            Console.WriteLine();

            CombineBmpFiles(outputPath, inputPattern);
            Console.WriteLine("\nГотово! Проверьте файл combined.bmp");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\nОшибка: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
    }
    */
}