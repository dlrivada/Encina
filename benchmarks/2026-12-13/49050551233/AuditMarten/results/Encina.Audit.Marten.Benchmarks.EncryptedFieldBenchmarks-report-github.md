```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.63 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                       | Mean           | Error         | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|--------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,187.941 ns |    37.7231 ns |    52.8826 ns |  1.220 |    0.04 |    4 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        |  88,254.324 ns | 1,057.1178 ns | 1,582.2442 ns | 33.767 |    1.09 |    7 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   2,595.795 ns |    25.9669 ns |    38.0620 ns |  0.993 |    0.03 |    3 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   4,688.990 ns |    76.4760 ns |   114.4657 ns |  1.794 |    0.07 |    5 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.024 ns |     0.0069 ns |     0.0103 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,442.418 ns |    35.3620 ns |    52.9282 ns |  0.935 |    0.03 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 110,776.653 ns | 1,787.8628 ns | 2,620.6264 ns | 42.385 |    1.52 |    8 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   5,115.203 ns |    61.0580 ns |    85.5947 ns |  1.957 |    0.06 |    6 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   2,615.527 ns |    48.2841 ns |    72.2693 ns |  1.000 |    0.00 |    3 |   0.0877 |        - |        - |    1504 B |        1.00 |
