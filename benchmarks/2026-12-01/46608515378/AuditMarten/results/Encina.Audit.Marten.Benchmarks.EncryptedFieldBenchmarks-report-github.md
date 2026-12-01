```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   5,032.081 ns |  2,219.3861 ns |   121.6520 ns |  1.101 |    0.02 |    2 |   0.4501 |   0.0076 |        - |    7568 B |        5.06 |
| Encrypt_VeryLong_64KB        | 156,983.411 ns |  5,295.1034 ns |   290.2425 ns | 34.352 |    0.24 |    4 | 137.6953 | 137.6953 | 137.6953 |  569709 B |      380.82 |
| Decrypt_Medium_256B          |   4,360.695 ns |    103.2960 ns |     5.6620 ns |  0.954 |    0.01 |    2 |   0.1068 |        - |        - |    1792 B |        1.20 |
| Decrypt_Long_4KB             |   7,878.010 ns |  2,673.1737 ns |   146.5257 ns |  1.724 |    0.03 |    3 |   1.3275 |        - |        - |   22272 B |       14.89 |
| DecryptOrPlaceholder_NullKey |       1.454 ns |      0.0503 ns |     0.0028 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,678.159 ns |    725.0731 ns |    39.7437 ns |  0.805 |    0.01 |    2 |   0.0267 |        - |        - |     504 B |        0.34 |
| Decrypt_VeryLong_64KB        | 181,669.566 ns | 22,398.3082 ns | 1,227.7269 ns | 39.754 |    0.36 |    4 |  68.8477 |  68.8477 |  68.8477 |  350057 B |      234.00 |
| Encrypt_Long_4KB             |   9,104.645 ns |  1,476.2916 ns |    80.9205 ns |  1.992 |    0.02 |    3 |   2.2125 |   0.0763 |        - |   37112 B |       24.81 |
| Encrypt_Short_16B            |   4,570.089 ns |    669.2672 ns |    36.6848 ns |  1.000 |    0.00 |    2 |   0.0839 |        - |        - |    1496 B |        1.00 |
