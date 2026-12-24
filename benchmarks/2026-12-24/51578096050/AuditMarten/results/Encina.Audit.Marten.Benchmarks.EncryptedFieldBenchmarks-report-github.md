```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,090.090 ns |    122.3612 ns |     6.7070 ns |  1.257 |    0.00 |    2 |   0.0839 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 123,465.661 ns | 35,878.2978 ns | 1,966.6106 ns | 37.941 |    0.52 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,744.165 ns |    953.1216 ns |    52.2438 ns |  1.151 |    0.01 |    2 |   0.0191 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,422.519 ns |    878.9170 ns |    48.1764 ns |  2.281 |    0.01 |    3 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.312 ns |      0.1434 ns |     0.0079 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,409.670 ns |    663.3593 ns |    36.3610 ns |  1.048 |    0.01 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 114,786.511 ns |  3,035.1608 ns |   166.3674 ns | 35.274 |    0.06 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,209.416 ns |    795.7243 ns |    43.6163 ns |  2.523 |    0.01 |    3 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,254.179 ns |     68.5993 ns |     3.7602 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
