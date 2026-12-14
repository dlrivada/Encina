```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean            | Error          | StdDev      | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |----------------:|---------------:|------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,062.7105 ns |    611.9116 ns |  33.5409 ns |  1.170 |    0.01 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        |  85,760.8702 ns |  8,673.7737 ns | 475.4388 ns | 32.764 |    0.20 |    5 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   2,547.9306 ns |  1,104.7919 ns |  60.5574 ns |  0.973 |    0.02 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   4,716.0508 ns |  3,751.1666 ns | 205.6141 ns |  1.802 |    0.07 |    3 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       0.9323 ns |      0.0940 ns |   0.0052 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,224.1696 ns |  1,699.6090 ns |  93.1613 ns |  0.850 |    0.03 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 112,518.3706 ns | 17,592.7360 ns | 964.3172 ns | 42.986 |    0.36 |    6 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   5,727.7727 ns |  3,453.7541 ns | 189.3119 ns |  2.188 |    0.06 |    4 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   2,617.5814 ns |    218.6708 ns |  11.9861 ns |  1.000 |    0.00 |    2 |   0.0877 |        - |        - |    1504 B |        1.00 |
