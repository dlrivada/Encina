```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean            | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |----------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,142.4628 ns |    958.2363 ns |    52.5242 ns |  1.164 |    0.04 |    2 |   0.4501 |   0.0076 |        - |    7568 B |        5.06 |
| Encrypt_VeryLong_64KB        |  95,519.1137 ns | 22,053.1226 ns | 1,208.8061 ns | 35.383 |    1.06 |    4 | 137.8174 | 137.8174 | 137.8174 |  569709 B |      380.82 |
| Decrypt_Medium_256B          |   2,575.0723 ns |  1,171.9023 ns |    64.2359 ns |  0.954 |    0.03 |    2 |   0.1068 |        - |        - |    1792 B |        1.20 |
| Decrypt_Long_4KB             |   5,334.0547 ns |  2,869.8350 ns |   157.3053 ns |  1.976 |    0.07 |    3 |   1.3275 |   0.0076 |        - |   22272 B |       14.89 |
| DecryptOrPlaceholder_NullKey |       0.9688 ns |      0.1478 ns |     0.0081 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,241.1306 ns |    176.8623 ns |     9.6944 ns |  0.830 |    0.02 |    2 |   0.0267 |        - |        - |     504 B |        0.34 |
| Decrypt_VeryLong_64KB        | 112,832.6222 ns | 32,900.1983 ns | 1,803.3709 ns | 41.796 |    1.30 |    4 |  68.8477 |  68.8477 |  68.8477 |  350057 B |      234.00 |
| Encrypt_Long_4KB             |   5,697.2712 ns |  4,139.9908 ns |   226.9269 ns |  2.110 |    0.09 |    3 |   2.2125 |   0.0839 |        - |   37112 B |       24.81 |
| Encrypt_Short_16B            |   2,701.4135 ns |  1,549.9108 ns |    84.9558 ns |  1.000 |    0.00 |    2 |   0.0877 |        - |        - |    1496 B |        1.00 |
