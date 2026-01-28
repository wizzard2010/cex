using CexCon;
using System;
using System.IO;

public class SpriteToBmpConverter
{
    private static byte[] nesColors = new byte[]
    {
            117, 117, 117,//0x00
            39, 27, 143,//0x01
            0, 0, 171,//0x02
            71, 0, 159,//0x03
            143, 0, 119,//0x04
            171, 0, 19,//0x05
            167, 0, 0,//0x06
            127, 11, 0,//0x07
            67, 47, 0,//0x08
            0, 71, 0,//0x09
            0, 81, 0,//0x0A
            0, 63, 23,//0x0B
            27, 63, 95,//0x0C
            0, 0, 0,//0x0D
            0, 0, 0,//0x0E
            0, 0, 0,//0x0F
            188, 188, 188,//0x10
            0, 115, 239,//0x11
            35, 59, 239,//0x12
            131, 0, 243,//0x13
            191, 0, 191,//0x14
            231, 0, 91,//0x15
            219, 43, 0,//0x16
            203, 79, 15,//0x17
            139, 115, 0,//0x18
            0, 151, 0,//0x19
            0, 171, 0,//0x1A
            0, 147, 59,//0x1B
            0, 131, 139,//0x1C
            0, 0, 0,//0x1D
            0, 0, 0,//0x1E
            0, 0, 0,//0x1F
            255, 255, 255,//0x20
            63, 191, 255,//0x21
            95, 151, 255,//0x22
            167, 139, 253,//0x23
            247, 123, 255,//0x24
            255, 119, 183,//0x25
            255, 119, 99,//0x26
            255, 155, 59,//0x27
            243, 191, 63,//0x28
            131, 211, 19,//0x29
            79, 223, 75,//0x2A
            88, 248, 152,//0x2B
            0, 235, 219,//0x2C
            0, 0, 0,//0x2D
            0, 0, 0,//0x2E
            0, 0, 0,//0x2F
            255, 255, 255,//0x30
            171, 231, 255,//0x31
            199, 215, 255,//0x32
            215, 203, 255,//0x33
            255, 199, 255,//0x34
            255, 199, 219,//0x35
            255, 191, 179,//0x36
            255, 219, 171,//0x37
            255, 231, 163,//0x38
            227, 255, 163,//0x39
            171, 243, 191,//0x3A
            179, 255, 207,//0x3B
            159, 255, 243,//0x3C
            0, 0, 0,//0x3D
            0, 0, 0,//0x3E
            0, 0, 0//0x3F
    };

    // Конвертация данных в BMP с использованием фоновых тайлов
    public static byte[] ConvertToBmp(byte[] chrBank, byte[] levelData, byte[] attr)
    {
        const int width = 320;
        const int height = 160;
        const int spriteSize = 8;
        const int tilesX = 40;
        const int tilesY = 20;

        // 1. Создаем массив пикселей (правильная ориентация - сверху вниз)
        byte[] pixelData = new byte[width * height];

        // 2. Заполняем пиксельные данные из фоновых тайлов
        for (int tileY = 0; tileY < tilesY; tileY++)
        {
            for (int tileX = 0; tileX < tilesX; tileX++)
            {
                // Получаем индекс тайла из данных уровня
                int tileIndex = levelData[tileY * tilesX + tileX];

                // Фоновые тайлы находятся во второй половине CHR банка
                // Начало фоновых тайлов: 4096 байт (4KB)
                int tileOffset = 4096 + (tileIndex * 16);

                // Проверка границ
                if (tileOffset + 16 > chrBank.Length)
                {
                    // Если вышли за пределы, пробуем первую половину
                    tileOffset = tileIndex * 16;
                }

                // Позиция тайла на изображении (в пикселях)
                int pixelStartX = tileX * spriteSize;
                int pixelStartY = tileY * spriteSize; // Сверху вниз

                // Парсим данные тайла
                for (int y = 0; y < spriteSize; y++)
                {
                    if (tileOffset + y + 8 >= chrBank.Length) continue;

                    byte lowByte = chrBank[tileOffset + y];
                    byte highByte = chrBank[tileOffset + y + 8];

                    for (int x = 0; x < spriteSize; x++)
                    {
                        // Извлекаем биты (бит 7 = самый левый пиксель)
                        int bitPos = 7 - x;
                        int lowBit = (lowByte >> bitPos) & 1;
                        int highBit = (highByte >> bitPos) & 1;

                        // Комбинируем биты для получения индекса цвета (0-3)
                        int colorIndex = (((highBit << 1) | lowBit)); //TODO

                        // Градации серого (0=черный, 3=белый)
                        byte grayColor = (byte)(colorIndex * 85); // 0, 85, 170, 255

                        // Координаты пикселя (сверху вниз)
                        int pixelY = pixelStartY + y;
                        int pixelX = pixelStartX + x;

                        if (pixelY < height && pixelX < width)
                        {
                            // РАСЧЕТ ПРАВИЛЬНОЙ ПОЗИЦИИ (сверху вниз)
                            int pixelPos = pixelY * width + pixelX;
                            pixelData[pixelPos] = grayColor;
                        }
                    }
                }
            }
        }

        // 3. Создаем BMP файл - пишем строки в правильном порядке
        return CreateBmpFile(pixelData, width, height);
    }

    private static byte[] CreateBmpFile(byte[] pixelData, int width, int height)
    {
        const int bmpHeaderSize = 14;
        const int dibHeaderSize = 40;
        const int colorTableSize = 256 * 4;

        // Выравнивание строк (должно быть кратно 4 байтам)
        int rowSize = width;
        int padding = (4 - (rowSize % 4)) % 4;
        int paddedRowSize = rowSize + padding;
        int pixelDataSize = paddedRowSize * height;
        int fileSize = bmpHeaderSize + dibHeaderSize + colorTableSize + pixelDataSize;

        byte[] backgorund = new byte[16];
        byte[] foreground = new byte[16];

        byte[] bmpData = new byte[fileSize];
        int offset = 0;

        // === BMP File Header ===
        bmpData[offset++] = 0x42; // 'B'
        bmpData[offset++] = 0x4D; // 'M'
        WriteInt32(bmpData, ref offset, fileSize);
        WriteInt16(bmpData, ref offset, 0);
        WriteInt16(bmpData, ref offset, 0);
        WriteInt32(bmpData, ref offset, bmpHeaderSize + dibHeaderSize + colorTableSize);

        // === DIB Header ===
        WriteInt32(bmpData, ref offset, dibHeaderSize);
        WriteInt32(bmpData, ref offset, width);
        WriteInt32(bmpData, ref offset, height); // Положительная высота = снизу вверх
        WriteInt16(bmpData, ref offset, 1);
        WriteInt16(bmpData, ref offset, 8);
        WriteInt32(bmpData, ref offset, 0);
        WriteInt32(bmpData, ref offset, pixelDataSize);
        WriteInt32(bmpData, ref offset, 2835);
        WriteInt32(bmpData, ref offset, 2835);
        WriteInt32(bmpData, ref offset, 256);
        WriteInt32(bmpData, ref offset, 0);

        // === Color Table (градации серого) ===
        for (int i = 0; i < 256; i++)
        {
            if (i < 64)
            {
                //byte grayValue = (byte)i;
                //bmpData[offset++] = grayValue; // Blue
                //bmpData[offset++] = grayValue; // Green
                //bmpData[offset++] = grayValue; // Red
                //bmpData[offset++] = 0;         // Reserved
                bmpData[offset++] = nesColors[i*3+2]; // Blue
                bmpData[offset++] = nesColors[i*3+1]; // Green
                bmpData[offset++] = nesColors[i*3]; // Red
                bmpData[offset++] = 0;         // Reserved
            }
        }

        // === Pixel Data ===
        // ВАЖНО: BMP хранится СНИЗУ ВВЕРХ, но у нас данные уже сверху вниз
        // Чтобы получить правильную ориентацию, нужно записать строки в ОБРАТНОМ порядке

        // ВАРИАНТ 1: Записываем строки снизу вверх (стандартный BMP) - получим перевернутое
        // ВАРИАНТ 2: Записываем строки сверху вниз - получим правильное

        // Используем ВАРИАНТ 2: ЗАПИСЫВАЕМ СВЕРХУ ВНИЗ
        // Это значит, что первая строка в массиве pixelData станет первой строкой в BMP
        for (int y = 0; y < height; y++) // Начинаем с 0 (верхней строки)
        {
            int rowStart = y * width;

            // Копируем строку пикселей
            for (int x = 0; x < width; x++)
            {
                bmpData[offset++] = pixelData[rowStart + x];
            }

            // Добавляем padding
            for (int p = 0; p < padding; p++)
            {
                bmpData[offset++] = 0;
            }
        }

        return bmpData;
    }

    // Альтернативный вариант: создаем BMP с отрицательной высотой
    public static byte[] CreateBmpFileAlt(byte[] pixelData, int width, int height)
    {
        const int bmpHeaderSize = 14;
        const int dibHeaderSize = 40;
        const int colorTableSize = 256 * 4;

        int rowSize = width;
        int padding = (4 - (rowSize % 4)) % 4;
        int paddedRowSize = rowSize + padding;
        int pixelDataSize = paddedRowSize * height;
        int fileSize = bmpHeaderSize + dibHeaderSize + colorTableSize + pixelDataSize;

        byte[] bmpData = new byte[fileSize];
        int offset = 0;

        // === BMP Header ===
        bmpData[offset++] = 0x42;
        bmpData[offset++] = 0x4D;
        WriteInt32(bmpData, ref offset, fileSize);
        WriteInt16(bmpData, ref offset, 0);
        WriteInt16(bmpData, ref offset, 0);
        WriteInt32(bmpData, ref offset, bmpHeaderSize + dibHeaderSize + colorTableSize);

        // === DIB Header с ОТРИЦАТЕЛЬНОЙ высотой ===
        WriteInt32(bmpData, ref offset, dibHeaderSize);
        WriteInt32(bmpData, ref offset, width);
        WriteInt32(bmpData, ref offset, -height); // Отрицательная высота = сверху вниз!
        WriteInt16(bmpData, ref offset, 1);
        WriteInt16(bmpData, ref offset, 8);
        WriteInt32(bmpData, ref offset, 0);
        WriteInt32(bmpData, ref offset, pixelDataSize);
        WriteInt32(bmpData, ref offset, 2835);
        WriteInt32(bmpData, ref offset, 2835);
        WriteInt32(bmpData, ref offset, 256);
        WriteInt32(bmpData, ref offset, 0);

        // === Color Table ===
        for (int i = 0; i < 256; i++)
        {
            if (i < 64)
            {
                //byte grayValue = (byte)i;
                //bmpData[offset++] = grayValue; // Blue
                //bmpData[offset++] = grayValue; // Green
                //bmpData[offset++] = grayValue; // Red
                //bmpData[offset++] = 0;         // Reserved
                bmpData[offset++] = nesColors[i*3+2]; // Blue
                bmpData[offset++] = nesColors[i*3+1]; // Green
                bmpData[offset++] = nesColors[i*3]; // Red
                bmpData[offset++] = 0;         // Reserved
            }
            else
            {
                byte grayValue = (byte)i;
                bmpData[offset++] = grayValue; // Blue
                bmpData[offset++] = grayValue; // Green
                bmpData[offset++] = grayValue; // Red
                bmpData[offset++] = 0;         // Reserved
            }
        }

        // === Pixel Data для отрицательной высоты (сверху вниз) ===
        for (int y = 0; y < height; y++)
        {
            int rowStart = y * width;

            for (int x = 0; x < width; x++)
            {
                bmpData[offset++] = pixelData[rowStart + x];
            }

            for (int p = 0; p < padding; p++)
            {
                bmpData[offset++] = 0;
            }
        }

        return bmpData;
    }

    private static void WriteInt32(byte[] buffer, ref int offset, int value)
    {
        buffer[offset++] = (byte)(value & 0xFF);
        buffer[offset++] = (byte)((value >> 8) & 0xFF);
        buffer[offset++] = (byte)((value >> 16) & 0xFF);
        buffer[offset++] = (byte)((value >> 24) & 0xFF);
    }

    private static void WriteInt16(byte[] buffer, ref int offset, short value)
    {
        buffer[offset++] = (byte)(value & 0xFF);
        buffer[offset++] = (byte)((value >> 8) & 0xFF);
    }

    public static void SaveToFile(string fileName, byte[] chrBank, byte[] levelData, byte[] attributes, byte[] background, byte[] feroground, List<Sprite> sprites)
    {
        try
        {
            Console.WriteLine("Generating BMP from level data...");

            // Генерируем пиксельные данные (ориентация сверху вниз)
            const int width = 320;
            const int height = 160;
            byte[] pixelData = new byte[width * height];

            for (int tileY = 0; tileY < 20; tileY++)
            {
                for (int tileX = 0; tileX < 40; tileX++)
                {
                    int tileIndex = levelData[tileY * 40 + tileX];
                    int tileOffset = 4096 + (tileIndex * 16);

                    var colorHigh = GetAttribute((byte)tileX, (byte)tileY, attributes);

                    if (tileOffset + 16 > chrBank.Length)
                        tileOffset = tileIndex * 16;

                    int pixelStartX = tileX * 8;
                    int pixelStartY = tileY * 8;

                    for (int y = 0; y < 8; y++)
                    {
                        if (tileOffset + y + 8 >= chrBank.Length) continue;

                        byte lowByte = chrBank[tileOffset + y];
                        byte highByte = chrBank[tileOffset + y + 8];

                        for (int x = 0; x < 8; x++)
                        {
                            int bitPos = 7 - x;
                            int lowBit = (lowByte >> bitPos) & 1;
                            int highBit = (highByte >> bitPos) & 1;
                            int colorIndex = (((highBit << 1) | lowBit)| colorHigh);
                            //byte grayColor = (byte)(colorIndex * 85);


                            int pixelY = pixelStartY + y;
                            int pixelX = pixelStartX + x;

                            if (pixelY < height && pixelX < width)
                            {
                                int pixelPos = pixelY * width + pixelX;
                                //pixelData[pixelPos] = grayColor;
                                pixelData[pixelPos] = background[(byte)colorIndex];
                            }
                            else System.Diagnostics.Debugger.Break();
                        }
                    }
                }
            }

            foreach(var sprite in sprites)
            {
                var spriteCount = sprite.data.Length / 2;
                for (int i = 0; i< spriteCount; i++)
                {
                    //public void DrawTile(byte[] chrBank, byte tileNum, byte x, byte y, byte attr, byte[] pixelData)
                    DrawTile(chrBank, sprite.data[i*2], (sprite.x + i*8), (byte)sprite.y, sprite.data[i*2+1], feroground, pixelData);
                }
            }

            // Создаем BMP файл
            byte[] bmpBytes;
            //if (useTopDownFormat)
            //{
            // Используем отрицательную высоту для top-down
            bmpBytes = CreateBmpFileAlt(pixelData, width, height);
            Console.WriteLine("Created top-down BMP (negative height in header)");
            //}
            //else
            //{
            // Используем стандартный BMP, но записываем строки сверху вниз
            //bmpBytes = CreateBmpFile(pixelData, width, height);
            // Console.WriteLine("Created standard BMP with top-down pixel order");
            //}

            File.WriteAllBytes(fileName, bmpBytes);
            Console.WriteLine($"Saved to: {fileName} ({bmpBytes.Length} bytes)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }

    private static byte GetAttribute(byte x, byte y, byte[] attr)
    {
        int realX = x + 4;  // Смещение уровня
        int realY = y + 7;

        bool isSecondTable = realX >= 32;
        int tableOffset, attrTableX;

        if (isSecondTable)
        {
            int secondTableX = realX - 32;
            if (secondTableX >= 12) return 0;
            tableOffset = 64;  // Вторая таблица attr[64-127]
            attrTableX = secondTableX;
        }
        else
        {
            tableOffset = 0;   // Первая таблица attr[0-63]
            attrTableX = realX;
        }

        // ✓ БЛОК 4×4 тайлов = 1 БАЙТ атрибутов (НЕ 2!)
        int blockX = attrTableX / 4;  // 0-7
        int blockY = realY / 4;       // 0-7
        int attrIndex = blockY * 8 + blockX;  // 0-63

        if (attrIndex < 0 || attrIndex >= 64)
            return 0;

        // ✓ Читаем 1 байт (НЕ 2!)
        byte attrByte = attr[tableOffset + attrIndex];

        //// Позиция тайла в блоке 4×4
        //int localX = attrTableX % 4;  // 0-3
        //int localY = realY % 4;       // 0-3
        //int attrPos = localY * 2 + localX;  // 0=ЛВ, 1=ПВ, 2=ЛН, 3=ПН

        // ✓ ПРАВИЛЬНЫЙ расчет позиции в байте 8×8
        int tileX8 = attrTableX % 4;  // 0-3 в 8-пикс блоке по X
        int tileY8 = realY % 4;       // 0-3 в 8-пикс блоке по Y

        // Группы по 2 тайла (x=[0,1] или x=[2,3]), (y=[0,1] или y=[2,3])
        int groupX = tileX8 / 2;      // 0 для x=[0,1], 1 для x=[2,3]
        int groupY = tileY8 / 2;      // 0 для y=[0,1], 1 для y=[2,3]

        // Позиция группы в байте: 0=верх-лев, 1=верх-прав, 2=низ-лев, 3=низ-прав
        int groupPos = groupY * 2 + groupX;  // 0,1,2,3

        // ✓ Сдвиг по вашим маскам:
        // groupPos=0 (x0-1,y0-1): >> 0, & 00000011b
        // groupPos=1 (x2-3,y0-1): >> 2, & 00001100b  
        // groupPos=2 (x0-1,y2-3): >> 4, & 00110000b
        // groupPos=3 (x2-3,y2-3): >> 6, & 11000000b
        int shift = groupPos * 2;

        return (byte)(((attrByte >> shift) & 0x03) << 2);
    }

    public static void DrawTile(byte[] chrBank, byte tileNum, int x, byte y, byte attr, byte[] foreground, byte[] pixelData)
    {
        // Флаг для 8x16 спрайтов (бит 5 регистра $2000)
        bool is8x16Mode = true; // предполагаем, что режим включен по условию

        // Определяем, какой спрайт рисовать
        if (is8x16Mode)
        {
            // Для 8x16 спрайтов четный номер тайла - верхняя половина
            // Нечетный номер - нижняя половина
            bool isOddTile = (tileNum & 0x01) == 0x01;

            if (isOddTile)
            {
                // Для нечетного номера рисуем как нижнюю половину
                Draw8x8Tile(chrBank, tileNum, x, (byte)(y + 8), attr, foreground, pixelData);
            }
            else
            {
                bool flipVertical = (attr & 0x80) != 0;
                if (flipVertical)
                {
                    // Для четного номера рисуем как верхнюю половину
                    Draw8x8Tile(chrBank, (byte)(tileNum+1), x, y, attr, foreground, pixelData);
                    // И нижнюю половину (следующий тайл)
                    Draw8x8Tile(chrBank, (byte)(tileNum), x, (byte)(y + 8), attr, foreground, pixelData);
                }
                else
                {
                    // Для четного номера рисуем как верхнюю половину
                    Draw8x8Tile(chrBank, tileNum, x, y, attr, foreground, pixelData);
                    // И нижнюю половину (следующий тайл)
                    Draw8x8Tile(chrBank, (byte)(tileNum + 1), x, (byte)(y + 8), attr, foreground, pixelData);
                }
            }
        }
        else
        {
            // Режим 8x8
            Draw8x8Tile(chrBank, tileNum, x, y, attr, foreground, pixelData);
        }
    }

    private static void Draw8x8Tile(byte[] chrBank, byte tileNum, int x, byte y, byte attr, byte[] foreground, byte[] pixelData)
    {
        const int SCREEN_WIDTH = 320;
        const int SCREEN_HEIGHT = 160;

        // Атрибуты спрайта
        bool flipHorizontal = (attr & 0x40) != 0; // Горизонтальное отражение
        bool flipVertical = (attr & 0x80) != 0;   // Вертикальное отражение
        int palette = (attr & 0x03) * 4;          // Палитра (0-3)

        // Вычисляем адрес тайла в CHR банке
        // 16 байт на спрайт, 256 спрайтов
        int tileAddress = tileNum * 16;

        if (tileAddress + 16 > chrBank.Length)
            return; // Выход за границы банка

        // Читаем данные тайла
        byte[] tileData = new byte[16];
        Array.Copy(chrBank, tileAddress, tileData, 0, 16);

        // Рисуем 8x8 тайл
        for (int tileY = 0; tileY < 8; tileY++)
        {
            // Вычисляем реальные координаты Y с учетом отражения
            int actualTileY = flipVertical ? (7 - tileY) : tileY;

            // Байты с низким и высоким битом пикселей
            byte lowByte = tileData[actualTileY];
            byte highByte = tileData[actualTileY + 8];

            for (int tileX = 0; tileX < 8; tileX++)
            {
                // Вычисляем реальные координаты X с учетом отражения
                int actualTileX = flipHorizontal ? (7 - tileX) : tileX;

                // Извлекаем биты для пикселя
                int bitMask = 0x80 >> actualTileX;
                int lowBit = (lowByte & bitMask) != 0 ? 1 : 0;
                int highBit = (highByte & bitMask) != 0 ? 2 : 0;

                // Номер цвета в палитре (0-3)
                int colorIndex = lowBit | highBit;

                // Если цвет 0 - это прозрачный пиксель (обычно для спрайтов)
                if (colorIndex == 0)
                    continue;

                // Полный номер цвета (0-16)
                int color = palette + colorIndex;

                // Вычисляем координаты на экране
                int screenX = x + tileX;
                int screenY = y + tileY;

                // Проверяем границы экрана
                if (screenX >= 0 && screenX < SCREEN_WIDTH &&
                    screenY >= 0 && screenY < SCREEN_HEIGHT)
                {
                    int pixelIndex = screenY * SCREEN_WIDTH + screenX;
                    if (pixelIndex < pixelData.Length)
                    {
                        pixelData[pixelIndex] = foreground[(byte)color];
                    }
                }
            }
        }
    }
}