```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,636.679 ns |    559.7637 ns |    30.6825 ns |  1.068 |    0.01 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 146,752.788 ns | 29,087.3277 ns | 1,594.3746 ns | 33.799 |    0.33 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   4,371.333 ns |    827.6745 ns |    45.3676 ns |  1.007 |    0.01 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,305.845 ns |  2,393.7355 ns |   131.2087 ns |  1.683 |    0.03 |    3 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.306 ns |      0.0648 ns |     0.0036 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,729.179 ns |     81.9700 ns |     4.4931 ns |  0.859 |    0.00 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 169,824.590 ns | 14,992.7693 ns |   821.8043 ns | 39.113 |    0.18 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,134.893 ns |  1,317.1234 ns |    72.1960 ns |  1.874 |    0.01 |    3 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   4,341.918 ns |    190.7016 ns |    10.4530 ns |  1.000 |    0.00 |    2 |   0.0839 |        - |        - |    1504 B |        1.00 |
