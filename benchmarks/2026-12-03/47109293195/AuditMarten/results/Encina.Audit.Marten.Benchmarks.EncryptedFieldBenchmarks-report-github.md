```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean          | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |--------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |  3,183.644 ns |    215.0078 ns |    11.7853 ns |  1.360 |    0.01 |    2 |   0.0877 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 95,528.899 ns | 25,644.6756 ns | 1,405.6712 ns | 40.813 |    0.58 |    5 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |  2,718.581 ns |     89.9971 ns |     4.9330 ns |  1.161 |    0.01 |    2 |   0.0191 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |  5,939.324 ns |  1,729.9389 ns |    94.8238 ns |  2.537 |    0.04 |    3 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |      1.009 ns |      0.1197 ns |     0.0066 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |  2,313.066 ns |    456.4361 ns |    25.0188 ns |  0.988 |    0.01 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 93,988.262 ns |  4,753.3825 ns |   260.5489 ns | 40.155 |    0.28 |    5 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |  7,139.608 ns |  2,279.9734 ns |   124.9730 ns |  3.050 |    0.05 |    4 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |  2,340.714 ns |    323.2927 ns |    17.7208 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
