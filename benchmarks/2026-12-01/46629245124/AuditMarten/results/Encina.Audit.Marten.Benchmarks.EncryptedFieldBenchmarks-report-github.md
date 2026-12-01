```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,374.761 ns |    148.1491 ns |     8.1206 ns |  1.239 |    0.01 |    2 |   0.0839 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 126,324.904 ns | 14,321.7597 ns |   785.0240 ns | 35.772 |    0.32 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,999.571 ns |    399.9815 ns |    21.9243 ns |  1.133 |    0.01 |    2 |   0.0153 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,731.921 ns |    145.9953 ns |     8.0025 ns |  2.190 |    0.02 |    3 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.379 ns |      0.1996 ns |     0.0109 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,519.081 ns |     54.4547 ns |     2.9848 ns |  0.997 |    0.01 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 124,339.490 ns | 25,684.4525 ns | 1,407.8515 ns | 35.210 |    0.43 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,806.040 ns |    991.0152 ns |    54.3209 ns |  2.494 |    0.02 |    3 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,531.511 ns |    525.6686 ns |    28.8137 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
