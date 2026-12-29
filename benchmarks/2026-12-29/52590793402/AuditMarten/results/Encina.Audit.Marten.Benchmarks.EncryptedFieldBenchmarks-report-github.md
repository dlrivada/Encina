```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,362.408 ns |    307.6457 ns |    16.8631 ns |  1.232 |    0.00 |    2 |   0.0839 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 128,456.876 ns | 33,644.5072 ns | 1,844.1690 ns | 36.270 |    0.45 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,992.513 ns |    542.5468 ns |    29.7388 ns |  1.127 |    0.01 |    2 |   0.0153 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,781.390 ns |    566.7081 ns |    31.0632 ns |  2.197 |    0.01 |    3 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.392 ns |      0.1060 ns |     0.0058 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,610.461 ns |    207.3955 ns |    11.3680 ns |  1.019 |    0.00 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 126,040.337 ns | 21,849.5414 ns | 1,197.6471 ns | 35.588 |    0.30 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,823.764 ns |    905.2024 ns |    49.6172 ns |  2.491 |    0.01 |    3 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,541.647 ns |     75.9253 ns |     4.1617 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
