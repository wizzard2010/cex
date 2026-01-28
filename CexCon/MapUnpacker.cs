
using System;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CexCon
{
    internal class MapUnpacker
    {
        private NesFileReader reader;
        private byte[] pack_buf = new byte[0xFFFF+1];
        private byte[] ppu_buf = new byte[16];
        private byte[] ppu_stream = new byte[2048];
        int ppu_offset = 0;
        byte ppu_bit = 0;
        int data_start = 0xE45D;
        //real_offset = data_start - 0x8000 + 0x10;
        int pack_offset;
        private byte[] output_buffer = new byte[400];
        int count = 0;
        byte[] attr = new byte[64*2];

        byte[] backgorund = new byte[16];
        byte[] foreground = new byte[16];
        public byte[] Attributes => attr;
        public byte[] Background => backgorund;
        public byte[] Foreground => foreground;

        public List<Sprite> Sprites = new List<Sprite>();

        private static Dictionary<int, (ushort pointer, int count)> _types = new()
        {
            [0x81] = (0xB598, 2),
            [0x82] = (0xB5AC, 2),
            [0x83] = (0xB5BC, 2),
            [0x84] = (0xB4FE, 2),
            [0x85] = (0xB516, 2),
            [0x86] = (0xB52E, 1),
            [0x87] = (0xB554, 2),
            [0x88] = (0xB560, 2),
            [0x89] = (0xB57C, 2),
            [0x8A] = (0xB5C0, 2),
            [0x8B] = (0xB5C4, 2),
            [0x8C] = (0xB5C8, 2),
            [0x8D] = (0xB5CC, 2),
            [0x8E] = (0xB5D0, 2),
            [0x8F] = (0xB5D8, 2),
            [0x90] = (0xB5B0, 1),
            [0x91] = (0xB5B2, 1),
            [0x92] = (0xB5B4, 1),
            [0x93] = (0xB5B6, 1),
            [0x94] = (0xB5B8, 1),
            [0x95] = (0xB5BA, 1),
            [0x96] = (0xB5DC, 2),
            [0x97] = (0xB5E0, 2),
            [0x98] = (0xB5E4, 2),
            [0x99] = (0xB5E8, 2),
            [0x9A] = (0xB5EC, 2),
            [0x9B] = (0xB5F0, 2),
            [0x9C] = (0xB5F4, 2),
            [0x9F] = (0xB60C, 2),
            [0xA1] = (0xB618, 2),
            [0xA2] = (0xB610, 4),
            [0xA3] = (0xB620, 2),
            [0xA4] = (0xB624, 2),
            [0xA5] = (0xB628, 2),
        };

        public MapUnpacker(NesFileReader reader)
        {
            this.reader=reader;
            int offset = 0x8000;  // 32768

            //pack_offset = data_start;
            Array.Copy(reader.Prg.ToArray(), 0, pack_buf, offset, reader.Prg.Count);
        }

        public void ReadAllSprites(int roomNumber)
        {
            //A B C D E
            //N X   Y
            Sprites.Clear();
            var ptr = GetRoomPointer(roomNumber-1);
            Sprite sprite;
            do
            {
                sprite = new Sprite();

                var ofs = pack_buf[ptr];

                if (ofs == 0xFF) break;

                sprite.n = pack_buf[0xEB8F+ofs];

                //Y >= 0x12 && Y < 0x2A
                //похоже на направление 00 или FF
                if (ofs >= 0x12 && ofs < 0x2A)
                    sprite.dir = pack_buf[0xEBC0+ofs];

                sprite.x = pack_buf[ptr+1]*16;
                sprite.y += pack_buf[ptr+2]*8;

                // для ключа добавляем 4 пикселя
                if (sprite.n >= 0x90 && sprite.n <= 0x95)
                    sprite.x += 4;

                var y = (sprite.n & 0x7f) << 1;
                var a1 = pack_buf[0xAD93+y];
                var a2 = pack_buf[0xAD94+y];
                sprite.jmp = (a2 << 8) + a1;
                //System.Diagnostics.Debug.WriteLine(sprite.n.ToString("X2"), sprite.jmp.ToString("X2"));

                if (!_types.TryGetValue(sprite.n, out var info))
                {
                    Console.WriteLine($"Unknown sprite type: [{sprite.n:X2}] room [{roomNumber:X2}]");
                    ptr += 3;
                    continue;
                    //throw new Exception($"Unknown sprite type: [{sprite.n:X2}] room [{roomNumber:X2}]");
                }

                // номер спрайта
                // его атрибуты
                sprite.data = new byte[info.count*2];
                for (int i = 0; i < info.count * 2; i++)
                {
                    sprite.data[i] = pack_buf[info.pointer+i];
                }
                Sprites.Add(sprite);
                ptr += 3;
            } while (true);

            /*
                $4B => $A1
                $4D => $A2
                $51 => $A3
                $49 => $A4
                $4A => $A5
            */

            Dictionary<int, int> addidtionalType = new()
            {
                [0x4B] = 0xA1,
                [0x4D] = 0xA2,
                [0x51] = 0xA3,
                [0x49] = 0xA4,
                [0x4A] = 0xA5,
            };
            
            for (int x = 0; x<20; x++)
            {
                for (int y = 0; y<20; y++)
                {
                    var b = output_buffer[y*20+x];
                    if (addidtionalType.ContainsKey(b))
                    {
                        sprite = new Sprite();
                        sprite.n = addidtionalType[b];
                        sprite.x = x*16;
                        sprite.y = y*8;

                        if (!_types.TryGetValue(sprite.n, out var info))
                        {
                            Console.WriteLine($"Unknown sprite type: [{sprite.n:X2}] room [{roomNumber:X2}]");
                            ptr += 3;
                            continue;
                            //throw new Exception($"Unknown sprite type: [{sprite.n:X2}] room [{roomNumber:X2}]");
                        }

                        // номер спрайта
                        // его атрибуты
                        sprite.data = new byte[info.count*2];
                        for (int i = 0; i < info.count * 2; i++)
                        {
                            sprite.data[i] = pack_buf[info.pointer+i];
                        }
                        Sprites.Add(sprite);

                    }
                }
            }
            
        }

        public void PrintAllJmp()
        {
            for(int i = 0x81;i<=0xA5;i++)
            {
                var y = (i & 0x7f) << 1;
                var a1 = pack_buf[0xAD93+y];
                var a2 = pack_buf[0xAD94+y];
                var jmp = (a2 << 8) + a1;
                System.Diagnostics.Debug.WriteLine(jmp.ToString("X2"), i.ToString("X2"));
            }
        }

        public byte[] Unpack(int roomNumber)
        {
            pack_offset = data_start;
            ppu_stream = (roomNumber - 1) < 0x43 ? reader.ChrBanks[2] : reader.ChrBanks[3];
            var ppu_offs = (roomNumber - 1) *2;
            ppu_offset = pack_buf[0xE71C+ppu_offs] + (pack_buf[0xE71D+ppu_offs] << 8);
            append_missing_bytes(16);

            while (count < 400)
            {
                // Читаем data_byte и сбрасываем координаты
                int y = 0;
                byte data_byte = pack_buf[pack_offset + y];
                pack_offset++;

                int x = 0;

                // Основной цикл поиска совпадения
                while (true)
                {
                    byte a = pack_buf[pack_offset + y];

                    if (a == 0)
                    {
                        // Найдено совпадение до нуля - выводим байт
                        shift_left_ppu_buf(x);           // Сдвигаем ppu_buf на x байт
                        append_missing_bytes(x);         // Дописываем недостающие байты
                        output_buffer[count] = data_byte;
                        count++;
                        pack_offset = data_start;
                        break;
                    }
                    else if (a == ppu_buf[x])
                    {
                        // Продолжаем совпадение
                        x++;
                        y++;
                    }
                    else
                    {
                        // Несовпадение - ищем следующий ноль
                        do
                        {
                            y++;
                        }
                        while (pack_buf[pack_offset + y] != 0);

                        y++;  // Пропускаем сам ноль

                        if (pack_buf[pack_offset + y] != 0xFF)
                        {
                            pack_offset += y;
                        }

                        // Вместо goto возвращаемся к началу внешнего цикла
                        break;
                    }
                }
            }
            return output_buffer;
        }

        public byte[] GetNameTableData(byte[] levelData)
        {
            var result = new byte[levelData.Length*2];
            for (int i = 0; i < levelData.Length; i++)
            {
                result[i*2] = pack_buf[0xFF30 +levelData[i]];
                result[i*2+1] = pack_buf[0xFF94+levelData[i]];
            }
            return result;
        }

        //[0 1 2 3 4 5 6 7 8 9 A B C D E F]
        private void shift_left_ppu_buf(int x)
        {
            var start = 15 - x;
            if (x == 0) return;
            for (int i = x; i<16; i++)
            {
                ppu_buf[i - x] = ppu_buf[i];
            }
        }

        // если мы говорим 3, мы дописываем 3 байта в конец
        private void append_missing_bytes(int start_byte)
        {
            for (int i = 16 - start_byte; i < 16; i++)
            {
                byte bit = read_next_bit();
                ppu_buf[i] = (byte)(0x30 + bit);
            }
        }

        private byte read_next_bit()
        {
            var data = ppu_stream[ppu_offset];
            var bit = (data & (1 << 7-ppu_bit)) >> (7-ppu_bit);
            ppu_bit++;
            if (ppu_bit == 8)
            {
                ppu_offset++;
                ppu_bit = 0;
            }
            return (byte)bit;
        }

        private (byte attr_offs, byte attr_byte) get_attr(int x, int y)
        {
            byte offset = 0x00;

            // Проверяем, какая таблица имен (первая или вторая)
            if (x >= 0x20)
            {
                offset = 0x40;  // Смещение для второй таблицы
                x -= 0x20;      // Вычитаем длину первой таблицы (32 байта)
            }

            // Вычисляем базовый адрес палитры
            byte baseAddr = (byte)((y * 2) & 0xF8);  // Y*2, очистка 3 младших бит
            baseAddr += offset;

            // Добавляем X / 4
            baseAddr += (byte)(x >> 2);

            // Извлекаем биты для индекса
            byte verticalBit = (byte)(y & 0x02);     // Y & 2 (вертикальный бит)
            byte horizontalBit = (byte)(x>>1 & 0x01);   // X & 1 (горизонтальный бит)

            byte index = (byte)(verticalBit | horizontalBit);  // [Y%2][X%2] (0-3)

            // Таблица масок палитры (аналог $E913)
            byte[] paletteMasks = { 0x03, 0x0C, 0x30, 0xC0 };

            // Возвращаем маску палитры по индексу + смещение буфера атрибутов
            byte attr_byte = paletteMasks[index];
            byte attr_offs = baseAddr;

            return (attr_offs, attr_byte);  // Возврат tuple
        }
        public void load_pal()
        {
            var offset = 0xC53D;
            for (var i = 0;i<16;i++)
            {
                backgorund[i] = pack_buf[offset++];
            }

            for (var i = 0; i<16; i++)
            {
                foreground[i] = pack_buf[offset++];
            }
        }

        public byte[] load_attr()
        {
            var forbidden_bytes = new[] { 0x53, 0x09, 0x18, 0x1B, 0x1E, 0x21, 0x24, 0x27, 0x28, 0x2B, 0x2C, 0x2D, 0x2E };
            for (int i = 0; i<128; i++)
                attr[i] = 0;

            for (int i = 0; i<16; i++)
                attr[i] = pack_buf[0xB7AD+i];


            for (int y = 0; y< 20; y++)
            {
                for (int x = 0; x < 20; x++)
                {
                    var row_offset = y*(2*2+1)*2*2;//y*20
                    var real_x = x*2 + 4;
                    var real_y = y + 7;
                    (var attr_offs, var attr_byte) = get_attr(real_x, real_y);
                    byte temp_attr = (byte)((attr_byte ^ 0xFF) & attr[attr_offs]);
                    var data = output_buffer[row_offset+x];
                    if (forbidden_bytes.Contains(data)) continue;
                    attr_byte &= pack_buf[0xE9D2+data]; // чистый байт атрибутов смешиваем с палитрой
                    attr_byte |= temp_attr;
                    attr[attr_offs] |= attr_byte; // добавляем к результату
                }
            }
            return attr;
        }

        public int GetRoomPointer(int roomNumber)
        {
            var offset = 0xEF6B;

            if(roomNumber == 0) return offset;

            do
            {
                var data = pack_buf[offset];
                offset++;
                if (data == 0xFF)
                {
                    roomNumber--;
                }
            //};
            } while (roomNumber > 0);
            return offset;
        }
    }
}