```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.82GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error         | StdDev      | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|--------------:|------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |  3,145.9745 ns |    97.1505 ns |   5.3251 ns |  1.350 |    0.00 |    2 |   0.0877 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 94,966.5735 ns | 7,476.8234 ns | 409.8299 ns | 40.738 |    0.15 |    4 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |  2,708.1228 ns |   120.1907 ns |   6.5881 ns |  1.162 |    0.00 |    2 |   0.0191 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |  5,994.5513 ns |   654.4541 ns |  35.8728 ns |  2.571 |    0.01 |    3 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |      0.9366 ns |     0.0106 ns |   0.0006 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |  2,425.4921 ns |   118.8241 ns |   6.5131 ns |  1.040 |    0.00 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 92,598.7185 ns | 2,445.2216 ns | 134.0308 ns | 39.722 |    0.05 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |  6,922.3576 ns |   386.1483 ns |  21.1661 ns |  2.969 |    0.01 |    3 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |  2,331.1581 ns |     9.9191 ns |   0.5437 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
