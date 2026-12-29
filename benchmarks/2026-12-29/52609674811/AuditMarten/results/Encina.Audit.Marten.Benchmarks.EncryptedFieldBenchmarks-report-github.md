```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,374.195 ns |     71.3156 ns |     3.9090 ns |  1.232 |    0.01 |    2 |   0.0839 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 130,308.093 ns | 43,821.5309 ns | 2,402.0060 ns | 36.713 |    0.64 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,974.815 ns |    120.5115 ns |     6.6056 ns |  1.120 |    0.01 |    2 |   0.0153 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   8,104.732 ns |    981.6651 ns |    53.8084 ns |  2.283 |    0.02 |    3 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.384 ns |      0.1467 ns |     0.0080 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,618.945 ns |     43.7715 ns |     2.3993 ns |  1.020 |    0.01 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 124,115.174 ns |  4,605.9908 ns |   252.4699 ns | 34.968 |    0.25 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   9,047.876 ns |    655.3377 ns |    35.9213 ns |  2.549 |    0.02 |    3 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,549.504 ns |    526.4912 ns |    28.8588 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
