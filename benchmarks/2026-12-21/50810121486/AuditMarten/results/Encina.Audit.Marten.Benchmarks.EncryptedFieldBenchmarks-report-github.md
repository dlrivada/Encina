```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,762.369 ns |  3,200.3170 ns |   175.4202 ns |  1.124 |    0.05 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 108,492.519 ns | 28,568.2211 ns | 1,565.9206 ns | 32.422 |    0.41 |    4 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,115.846 ns |    419.9328 ns |    23.0179 ns |  0.931 |    0.01 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   5,468.193 ns |  2,709.6755 ns |   148.5265 ns |  1.634 |    0.04 |    3 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.126 ns |      0.0147 ns |     0.0008 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,978.109 ns |    148.6805 ns |     8.1497 ns |  0.890 |    0.00 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 125,532.306 ns | 16,643.0129 ns |   912.2597 ns | 37.514 |    0.25 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   6,002.150 ns |  2,949.1279 ns |   161.6517 ns |  1.794 |    0.04 |    3 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,346.271 ns |    162.5386 ns |     8.9093 ns |  1.000 |    0.00 |    2 |   0.0877 |        - |        - |    1504 B |        1.00 |
