```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |  2,520.7049 ns |    857.1209 ns |    46.9817 ns |  1.061 |    0.02 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 76,829.7684 ns | 27,955.6972 ns | 1,532.3461 ns | 32.338 |    0.59 |    4 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |  2,292.6057 ns |    190.9864 ns |    10.4686 ns |  0.965 |    0.01 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |  3,511.1918 ns |    846.8535 ns |    46.4189 ns |  1.478 |    0.02 |    3 |   1.3313 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |      0.9238 ns |      0.1110 ns |     0.0061 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |  2,108.9099 ns |    502.5218 ns |    27.5449 ns |  0.888 |    0.01 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 98,735.0019 ns |  3,652.7598 ns |   200.2201 ns | 41.558 |    0.25 |    5 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |  3,751.8818 ns |    837.8369 ns |    45.9247 ns |  1.579 |    0.02 |    3 |   2.2163 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |  2,375.9324 ns |    292.0143 ns |    16.0063 ns |  1.000 |    0.00 |    2 |   0.0877 |        - |        - |    1504 B |        1.00 |
