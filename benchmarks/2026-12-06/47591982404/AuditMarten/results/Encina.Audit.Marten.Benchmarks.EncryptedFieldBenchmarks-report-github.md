```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.97 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                       | Mean            | Error         | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |----------------:|--------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,012.7537 ns |    26.9081 ns |    38.5908 ns |  1.184 |    0.03 |    4 |   0.4501 |   0.0076 |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        |  84,982.3342 ns |   981.6862 ns | 1,438.9430 ns | 33.394 |    0.88 |    7 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   2,486.4002 ns |    23.9514 ns |    35.1077 ns |  0.977 |    0.02 |    3 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   4,573.0632 ns |    69.0242 ns |   101.1748 ns |  1.797 |    0.05 |    5 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       0.9766 ns |     0.0092 ns |     0.0138 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,201.6535 ns |    28.2519 ns |    40.5180 ns |  0.865 |    0.02 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 109,442.8907 ns | 1,440.4090 ns | 2,065.7917 ns | 43.006 |    1.18 |    8 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   4,988.8636 ns |   109.0493 ns |   159.8430 ns |  1.960 |    0.07 |    6 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   2,545.9067 ns |    35.4432 ns |    53.0498 ns |  1.000 |    0.00 |    3 |   0.0877 |        - |        - |    1504 B |        1.00 |
