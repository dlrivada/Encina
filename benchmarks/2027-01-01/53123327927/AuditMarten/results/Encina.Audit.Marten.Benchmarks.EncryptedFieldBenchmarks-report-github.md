```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean            | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |----------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,424.2573 ns |    178.7500 ns |     9.7979 ns |  1.338 |    0.00 |    2 |   0.0877 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 110,981.5147 ns | 23,639.9943 ns | 1,295.7879 ns | 43.374 |    0.44 |    5 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   2,989.8891 ns |    451.6063 ns |    24.7541 ns |  1.169 |    0.01 |    2 |   0.0191 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   6,755.8854 ns |    361.2826 ns |    19.8031 ns |  2.640 |    0.01 |    3 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       0.9942 ns |      0.2690 ns |     0.0147 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,684.8102 ns |    104.5379 ns |     5.7301 ns |  1.049 |    0.00 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 103,902.8743 ns | 23,607.7053 ns | 1,294.0180 ns | 40.608 |    0.44 |    5 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,256.3282 ns |  1,593.4925 ns |    87.3447 ns |  3.227 |    0.03 |    4 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   2,558.6922 ns |     39.2883 ns |     2.1535 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
