```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev      | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,847.288 ns |    612.1469 ns |  33.5538 ns |  1.223 |    0.01 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 144,122.135 ns | 11,496.8863 ns | 630.1831 ns | 36.368 |    0.16 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   4,443.190 ns |    170.7521 ns |   9.3595 ns |  1.121 |    0.00 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,154.828 ns |  1,891.4299 ns | 103.6757 ns |  1.805 |    0.02 |    3 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.302 ns |      0.0078 ns |   0.0004 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,733.014 ns |    285.9619 ns |  15.6745 ns |  0.942 |    0.00 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 169,155.891 ns |  2,576.6713 ns | 141.2360 ns | 42.685 |    0.11 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,039.537 ns |    291.6964 ns |  15.9889 ns |  2.029 |    0.01 |    3 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,962.874 ns |    206.4005 ns |  11.3135 ns |  1.000 |    0.00 |    2 |   0.0839 |        - |        - |    1504 B |        1.00 |
