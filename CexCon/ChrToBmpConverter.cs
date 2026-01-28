using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CexCon
{
    public class ChrToBmpConverter
    {
        public static byte[] ConvertChrToBmp(byte[] chrBank)
        {
            if (chrBank == null || chrBank.Length != 8192)
                throw new ArgumentException("CHR банк должен быть длиной 8192 байт (8KB)");

            // === НАСТРОЙКИ ===
            const int spriteWidth = 8;
            const int spriteHeight = 16;
            const int tileWidth = 8;
            const int tileHeight = 8;

            // Фиксированная ширина: 128 пикселей = 16 тайлов по 8 пикселей
            const int tilesPerRow = 16;

            // Спрайты: первые 4KB = 128 спрайтов (каждый по 32 байта)
            int totalSprites = 4096 / 32; // 128 спрайтов

            // Фон: следующие 4KB = 256 тайлов (каждый по 16 байт)
            int totalBgTiles = 4096 / 16; // 256 тайлов

            // Рассчитываем количество рядов для каждой секции
            int spritesPerRow = tilesPerRow; // 16 спрайтов в ряд
            int bgTilesPerRow = tilesPerRow; // 16 тайлов в ряд

            int spritesRows = (totalSprites + spritesPerRow - 1) / spritesPerRow;
            int bgRows = (totalBgTiles + bgTilesPerRow - 1) / bgTilesPerRow;

            // Размеры изображения
            int totalWidth = tilesPerRow * tileWidth; // 128 пикселей
            int totalHeight = (spritesRows * spriteHeight) + (bgRows * tileHeight);

            // Добавляем разделительную полосу (4 пикселя)
            //const int separatorHeight = 4;
            //totalHeight += separatorHeight;

            // === ПОДГОТОВКА BMP ===
            // Для 4-битных изображений: ширина в байтах должна быть кратна 4
            // Формула: ((ширина_в_пикселях * бит_на_пиксель + 31) / 32) * 4
            int rowSize = ((totalWidth * 4 + 31) / 32) * 4; // 4 бита на пиксель
            int pixelDataSize = rowSize * totalHeight;

            // Размер файла = заголовок файла + заголовок DIB + палитра + данные пикселей
            int bmpFileSize = 14 + 40 + 16 * 4 + pixelDataSize;

            byte[] bmpData = new byte[bmpFileSize];
            int offset = 0;

            // === BMP FILE HEADER (14 байт) ===
            // Сигнатура "BM" (2 байта)
            bmpData[offset++] = 0x42; // 'B' - первый байт сигнатуры
            bmpData[offset++] = 0x4D; // 'M' - второй байт сигнатуры

            // Размер файла в байтах (4 байта)
            // Младший байт первого (little-endian)
            WriteInt32(bmpFileSize, bmpData, offset);
            offset += 4;

            // Зарезервировано (4 байта)
            // Обычно 0, зарезервировано для приложений
            offset += 4;

            // Смещение до начала данных пикселей (4 байта)
            // От начала файла до начала bitmap data
            WriteInt32(14 + 40 + 16 * 4, bmpData, offset);
            offset += 4;

            // === DIB HEADER (BITMAPINFOHEADER, 40 байт) ===
            // Размер этого заголовка в байтах (4 байта)
            // 40 = размер BITMAPINFOHEADER
            WriteInt32(40, bmpData, offset);
            offset += 4;

            // Ширина изображения в пикселях (4 байта)
            WriteInt32(totalWidth, bmpData, offset);
            offset += 4;

            // Высота изображения в пикселях (4 байта)
            // Отрицательное значение = порядок сверху вниз (top-down)
            // Положительное значение = порядок снизу вверх (bottom-up)
            WriteInt32(-totalHeight, bmpData, offset);
            offset += 4;

            // Количество цветовых плоскостей (2 байта)
            // Всегда 1 для BMP
            WriteInt16(1, bmpData, offset);
            offset += 2;

            // Бит на пиксель (2 байта)
            // 1, 4, 8, 16, 24, 32
            // У нас 4 бита = 16 цветов
            WriteInt16(4, bmpData, offset);
            offset += 2;

            // Метод сжатия (4 байта)
            // 0 = BI_RGB (без сжатия)
            // 1 = BI_RLE8 (RLE для 8-битных)
            // 2 = BI_RLE4 (RLE для 4-битных)
            // 3 = BI_BITFIELDS (битовые маски)
            WriteInt32(0, bmpData, offset);
            offset += 4;

            // Размер данных пикселей в байтах (4 байта)
            // Может быть 0 если нет сжатия
            WriteInt32(pixelDataSize, bmpData, offset);
            offset += 4;

            // Горизонтальное разрешение в пикселях на метр (4 байта)
            // 2835 = 72 DPI (72 * 39.3701 ≈ 2835)
            WriteInt32(2835, bmpData, offset);
            offset += 4;

            // Вертикальное разрешение в пикселях на метр (4 байта)
            WriteInt32(2835, bmpData, offset);
            offset += 4;

            // Количество цветов в палитре (4 байта)
            // 0 = максимальное для глубины цвета
            // 16 = для 4-битных изображений (2^4 = 16 цветов)
            WriteInt32(16, bmpData, offset);
            offset += 4;

            // Количество важных цветов (4 байта)
            // 0 = все цвета важны
            WriteInt32(0, bmpData, offset);
            offset += 4;

            // === ПАЛИТРА (16 цветов × 4 байта = 64 байта) ===
            // Для 4-битных изображений: 16 записей
            // Каждая запись: B, G, R, Reserved (по 1 байту)
            for (int i = 0; i < 16; i++)
            {
                if (i < 4)
                {
                    // Серая палитра: 0%, 33%, 66%, 100%
                    byte intensity = (byte)(i * 85); // 0, 85, 170, 255
                    bmpData[offset++] = intensity; // Blue (0-255)
                    bmpData[offset++] = intensity; // Green (0-255)
                    bmpData[offset++] = intensity; // Red (0-255)
                }
                else
                {
                    // Остальные цвета палитры не используются
                    bmpData[offset++] = 0; // Blue
                    bmpData[offset++] = 0; // Green
                    bmpData[offset++] = 0; // Red
                }
                bmpData[offset++] = 0; // Reserved (обычно 0)
            }

            // === ДАННЫЕ ПИКСЕЛЕЙ ===
            // Начало данных пикселей
            int pixelDataStart = 14 + 40 + 16 * 4;

            // Заполняем все пиксели черным цветом (индекс 0)
            for (int i = 0; i < pixelDataSize; i++)
            {
                bmpData[offset++] = 0;
            }

            // === РИСУЕМ СПРАЙТЫ 8x16 (первые 4KB) ===
            int spritesStartY = 0;

            for (int spriteIndex = 0; spriteIndex < totalSprites; spriteIndex++)
            {
                // Позиция спрайта на изображении
                int spriteX = spriteIndex % spritesPerRow;
                int spriteY = spriteIndex / spritesPerRow;

                // Начальная позиция спрайта в пикселях
                int startX = spriteX * spriteWidth;
                int startY = spritesStartY + (spriteY * spriteHeight);

                // Оффсет в CHR банке (32 байта на спрайт)
                int chrOffset = spriteIndex * 32;

                // Спрайт состоит из двух тайлов по 8x8:
                // Верхняя половина (первые 16 байт)
                DrawTile8x8(chrBank, chrOffset, bmpData, pixelDataStart, rowSize,
                           startX, startY, totalWidth);

                // Нижняя половина (вторые 16 байт)
                DrawTile8x8(chrBank, chrOffset + 16, bmpData, pixelDataStart, rowSize,
                           startX, startY + 8, totalWidth);
            }

            // === РИСУЕМ РАЗДЕЛИТЕЛЬНУЮ ПОЛОСУ ===
            int separatorY = spritesRows * spriteHeight;
            //for (int y = 0; y < separatorHeight; y++)
            //{
            //    for (int x = 0; x < totalWidth; x++)
            //    {
            //        int currentY = separatorY + y;
            //        // Шахматный узор: чередуем цвета 2 и 1
            //        SetPixel4bit(bmpData, pixelDataStart, rowSize, x, currentY,
            //                    (x / 4 + y / 2) % 2 == 0 ? 2 : 1);
            //    }
            //}

            // === РИСУЕМ ФОН 8x8 (вторые 4KB) ===
            int bgStartY = separatorY;
            //int bgStartY = separatorY + separatorHeight;

            for (int tileIndex = 0; tileIndex < totalBgTiles; tileIndex++)
            {
                // Позиция тайла на изображении
                int tileX = tileIndex % bgTilesPerRow;
                int tileY = tileIndex / bgTilesPerRow;

                // Начальная позиция тайла в пикселях
                int startX = tileX * tileWidth;
                int startY = bgStartY + (tileY * tileHeight);

                // Оффсет в CHR банке (смещение 4096 + 16 байт на тайл)
                int chrOffset = 4096 + (tileIndex * 16);

                // Рисуем тайл фона
                DrawTile8x8(chrBank, chrOffset, bmpData, pixelDataStart, rowSize,
                           startX, startY, totalWidth);
            }

            return bmpData;
        }

        private static void DrawTile8x8(byte[] chrBank, int chrOffset, byte[] bmpData,
                                       int bmpStartOffset, int rowSize,
                                       int startX, int startY, int totalWidth)
        {
            for (int row = 0; row < 8; row++)
            {
                int y = startY + row;

                // В CHR: первые 8 байт = младшие биты пикселей
                //         вторые 8 байт = старшие биты пикселей
                byte lowByte = chrBank[chrOffset + row];
                byte highByte = chrBank[chrOffset + row + 8];

                // Вычисляем адрес строки в данных BMP
                int rowOffset = bmpStartOffset + y * rowSize;

                for (int col = 0; col < 8; col++)
                {
                    int x = startX + col;
                    if (x >= totalWidth) continue;

                    // Получаем биты для пикселя (справа налево)
                    int bitMask = 1 << (7 - col);
                    int lowBit = (lowByte & bitMask) != 0 ? 1 : 0;
                    int highBit = (highByte & bitMask) != 0 ? 1 : 0;

                    // Индекс цвета: 0-3 (2 бита = 4 цвета)
                    // Старший бит ×2 + младший бит
                    int colorIndex = (highBit << 1) | lowBit;

                    // Устанавливаем пиксель в BMP
                    SetPixel4bit(bmpData, bmpStartOffset, rowSize, x, y, colorIndex);
                }
            }
        }

        private static void SetPixel4bit(byte[] bmpData, int bmpStartOffset, int rowSize,
                                        int x, int y, int colorIndex)
        {
            // Вычисляем строку
            int rowOffset = bmpStartOffset + y * rowSize;

            // В 4-битных BMP: 2 пикселя в 1 байте
            // Четные X = старшие 4 бита, нечетные X = младшие 4 бита
            int pixelPos = rowOffset + x / 2;
            bool isHighNibble = (x % 2) == 0;

            if (isHighNibble)
            {
                // Сохраняем младшие 4 бита, устанавливаем старшие 4 бита
                bmpData[pixelPos] = (byte)((bmpData[pixelPos] & 0x0F) | (colorIndex << 4));
            }
            else
            {
                // Сохраняем старшие 4 бита, устанавливаем младшие 4 бита
                bmpData[pixelPos] = (byte)((bmpData[pixelPos] & 0xF0) | colorIndex);
            }
        }

        public static void SaveChrBankAsBmp(byte[] chrBank, string outputPath)
        {
            byte[] bmpData = ConvertChrToBmp(chrBank);
            File.WriteAllBytes(outputPath, bmpData);
        }

        private static void WriteInt32(int value, byte[] buffer, int offset)
        {
            // Little-endian запись 32-битного числа
            buffer[offset] = (byte)(value & 0xFF);           // Младший байт
            buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
            buffer[offset + 2] = (byte)((value >> 16) & 0xFF);
            buffer[offset + 3] = (byte)((value >> 24) & 0xFF); // Старший байт
        }

        private static void WriteInt16(short value, byte[] buffer, int offset)
        {
            // Little-endian запись 16-битного числа
            buffer[offset] = (byte)(value & 0xFF);           // Младший байт
            buffer[offset + 1] = (byte)((value >> 8) & 0xFF); // Старший байт
        }
    }
}
