```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.91 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,878.768 ns |    269.2693 ns |    14.7596 ns |  1.211 |    0.01 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 149,942.377 ns | 33,862.0923 ns | 1,856.0955 ns | 37.209 |    0.42 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   4,474.050 ns |  1,121.3458 ns |    61.4647 ns |  1.110 |    0.01 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,672.224 ns |    968.5475 ns |    53.0894 ns |  1.904 |    0.01 |    3 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.303 ns |      0.0146 ns |     0.0008 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,786.479 ns |    255.0907 ns |    13.9824 ns |  0.940 |    0.00 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 170,370.490 ns | 23,127.9273 ns | 1,267.7197 ns | 42.279 |    0.31 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   7,933.120 ns |  3,059.5052 ns |   167.7018 ns |  1.969 |    0.04 |    3 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   4,029.745 ns |    294.5669 ns |    16.1462 ns |  1.000 |    0.00 |    2 |   0.0839 |        - |        - |    1504 B |        1.00 |
