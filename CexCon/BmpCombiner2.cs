using System;
using System.IO;

class BmpCombiner2
{
    private const int SOURCE_WIDTH = 320;
    private const int SOURCE_HEIGHT = 160;
    private const int COPY_WIDTH = 304; // 320 - 16
    private const int SOURCES_PER_ROW = 10;
    private const int SOURCES_PER_COLUMN = 10;
    private const int DEST_WIDTH = COPY_WIDTH * (SOURCES_PER_ROW - 1) + SOURCE_WIDTH; // 3056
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
            int gridCol = (fileIndex - 1) % SOURCES_PER_ROW; // 0-9
            int gridRow = (fileIndex - 1) / SOURCES_PER_ROW; // 0-9

            // Определяем ширину копирования для этой комнаты
            int copyWidth = (gridCol == SOURCES_PER_ROW - 1) ? SOURCE_WIDTH : COPY_WIDTH;

            // Координаты в выходном BMP (снизу вверх)
            // room1-room10: нижняя строка сетки
            // room91-room100: верхняя строка сетки
            int destStartX = gridCol * COPY_WIDTH; // Каждая предыдущая комната занимает 304 пикселя
            int destStartY = (SOURCES_PER_COLUMN - 1 - gridRow) * SOURCE_HEIGHT;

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

                // Копируем данные в выходной массив
                for (int srcY = 0; srcY < SOURCE_HEIGHT; srcY++)
                {
                    int sourceRowIndex = (SOURCE_HEIGHT - 1 - srcY) * sourceRowSize;
                    int destY = destStartY + srcY;
                    int destRowIndex = destY * destRowSize + destStartX;

                    // Копируем строку
                    for (int x = 0; x < copyWidth; x++)
                    {
                        destImageData[destRowIndex + x] = sourceImageData[sourceRowIndex + x];
                    }
                }
            }

            Console.WriteLine($"Обработан файл: {fileName} -> позиция [{gridCol}, {gridRow}], ширина: {copyWidth}px");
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

            // Данные изображения
            writer.Write(destImageData);
        }

        Console.WriteLine($"\nФайл создан: {outputPath}");
        Console.WriteLine($"Размер: {DEST_WIDTH}x{DEST_HEIGHT} пикселей");
        Console.WriteLine($"Формат: 8-bit (256 цветов)");
        Console.WriteLine($"Логика копирования:");
        Console.WriteLine($"  - Каждая комната: {COPY_WIDTH}px (кроме последней в ряду)");
        Console.WriteLine($"  - Последняя комната в ряду: {SOURCE_WIDTH}px");
        Console.WriteLine($"  - Итоговая ширина: {COPY_WIDTH}*9 + {SOURCE_WIDTH} = {DEST_WIDTH}px");
    }
}