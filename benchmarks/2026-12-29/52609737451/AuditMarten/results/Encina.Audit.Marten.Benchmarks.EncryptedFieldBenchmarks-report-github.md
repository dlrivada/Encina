```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error         | StdDev      | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|--------------:|------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,932.796 ns |    304.192 ns |  16.6738 ns |  1.204 |    0.00 |    2 |   0.2975 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 130,588.627 ns | 11,908.451 ns | 652.7424 ns | 31.881 |    0.15 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   4,447.992 ns |    532.094 ns |  29.1659 ns |  1.086 |    0.01 |    2 |   0.0687 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   8,235.816 ns |    932.591 ns |  51.1185 ns |  2.011 |    0.01 |    3 |   0.8850 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.420 ns |      2.215 ns |   0.1214 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,856.729 ns |    142.094 ns |   7.7886 ns |  0.942 |    0.00 |    2 |   0.0153 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 127,682.257 ns | 13,193.498 ns | 723.1802 ns | 31.171 |    0.16 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   9,118.022 ns |  3,090.220 ns | 169.3854 ns |  2.226 |    0.04 |    3 |   1.4648 |   0.0610 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   4,096.144 ns |    169.466 ns |   9.2890 ns |  1.000 |    0.00 |    2 |   0.0534 |        - |        - |    1504 B |        1.00 |
