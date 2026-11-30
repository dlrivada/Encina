```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,865.361 ns |    804.6776 ns |    44.1071 ns |  1.066 |    0.01 |    2 |   0.4501 |   0.0076 |        - |    7568 B |        5.06 |
| Encrypt_VeryLong_64KB        | 155,111.295 ns | 22,151.3452 ns | 1,214.1900 ns | 33.987 |    0.30 |    4 | 137.6953 | 137.6953 | 137.6953 |  569709 B |      380.82 |
| Decrypt_Medium_256B          |   4,391.193 ns |    148.0641 ns |     8.1159 ns |  0.962 |    0.01 |    2 |   0.1068 |        - |        - |    1792 B |        1.20 |
| Decrypt_Long_4KB             |   7,861.697 ns |  3,393.9727 ns |   186.0351 ns |  1.723 |    0.04 |    3 |   1.3275 |        - |        - |   22272 B |       14.89 |
| DecryptOrPlaceholder_NullKey |       1.307 ns |      0.1270 ns |     0.0070 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,923.451 ns |  1,842.1800 ns |   100.9761 ns |  0.860 |    0.02 |    2 |   0.0229 |        - |        - |     504 B |        0.34 |
| Decrypt_VeryLong_64KB        | 175,669.741 ns | 23,696.7707 ns | 1,298.9000 ns | 38.492 |    0.32 |    4 |  68.8477 |  68.8477 |  68.8477 |  350057 B |      234.00 |
| Encrypt_Long_4KB             |   9,208.193 ns |  1,632.8961 ns |    89.5045 ns |  2.018 |    0.02 |    3 |   2.2125 |   0.0763 |        - |   37112 B |       24.81 |
| Encrypt_Short_16B            |   4,563.935 ns |    524.3279 ns |    28.7402 ns |  1.000 |    0.00 |    2 |   0.0839 |        - |        - |    1496 B |        1.00 |
