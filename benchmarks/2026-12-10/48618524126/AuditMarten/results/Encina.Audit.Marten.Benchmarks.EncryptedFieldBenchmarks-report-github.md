```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error         | StdDev      | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|--------------:|------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,630.862 ns |   830.7935 ns |  45.5386 ns |  1.176 |    0.01 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 107,612.657 ns | 5,960.8119 ns | 326.7322 ns | 34.845 |    0.23 |    4 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,300.349 ns |   130.2983 ns |   7.1421 ns |  1.069 |    0.01 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   4,959.377 ns |   385.5232 ns |  21.1318 ns |  1.606 |    0.01 |    3 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.125 ns |     0.0023 ns |   0.0001 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,782.366 ns |    43.7720 ns |   2.3993 ns |  0.901 |    0.01 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 127,146.044 ns | 8,091.2938 ns | 443.5111 ns | 41.169 |    0.28 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   5,506.779 ns | 1,043.2222 ns |  57.1825 ns |  1.783 |    0.02 |    3 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,088.460 ns |   397.5743 ns |  21.7924 ns |  1.000 |    0.00 |    2 |   0.0877 |        - |        - |    1504 B |        1.00 |
