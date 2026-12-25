```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                       | Mean            | Error         | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |----------------:|--------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,069.6880 ns |    27.0443 ns |    37.9124 ns |  1.237 |    0.03 |    4 |   0.4501 |   0.0076 |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        |  83,964.7974 ns |   963.9789 ns | 1,442.8384 ns | 33.844 |    0.82 |    6 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   2,537.4939 ns |    32.6764 ns |    46.8635 ns |  1.023 |    0.03 |    3 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   4,449.3222 ns |   156.2949 ns |   229.0951 ns |  1.793 |    0.10 |    5 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       0.9950 ns |     0.0087 ns |     0.0130 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,245.2527 ns |    22.7260 ns |    33.3115 ns |  0.905 |    0.02 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 107,390.2999 ns | 1,665.6758 ns | 2,441.5262 ns | 43.286 |    1.23 |    7 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   4,237.0927 ns |    72.3990 ns |   108.3634 ns |  1.708 |    0.05 |    5 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   2,481.7046 ns |    30.0019 ns |    44.9054 ns |  1.000 |    0.00 |    3 |   0.0877 |        - |        - |    1504 B |        1.00 |
