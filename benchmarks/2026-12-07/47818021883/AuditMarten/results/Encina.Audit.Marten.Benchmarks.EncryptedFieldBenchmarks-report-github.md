```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean            | Error           | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |----------------:|----------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   2,666.2697 ns |   1,484.4194 ns |    81.3660 ns |  1.088 |    0.03 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        |  81,906.6789 ns |   9,767.9538 ns |   535.4145 ns | 33.416 |    0.60 |    4 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   2,475.8513 ns |   1,344.1458 ns |    73.6772 ns |  1.010 |    0.03 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   3,866.5090 ns |   5,236.4736 ns |   287.0288 ns |  1.577 |    0.10 |    3 |   1.3313 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       0.9779 ns |       0.5447 ns |     0.0299 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,058.7088 ns |     377.2587 ns |    20.6788 ns |  0.840 |    0.02 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 106,080.3705 ns | 100,456.0012 ns | 5,506.3324 ns | 43.278 |    2.08 |    5 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   4,247.8519 ns |   5,219.1334 ns |   286.0783 ns |  1.733 |    0.11 |    3 |   2.2163 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   2,451.7451 ns |     885.6208 ns |    48.5439 ns |  1.000 |    0.00 |    2 |   0.0877 |        - |        - |    1504 B |        1.00 |
