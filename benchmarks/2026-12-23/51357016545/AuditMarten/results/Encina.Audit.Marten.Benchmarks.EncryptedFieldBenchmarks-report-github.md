```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,045.587 ns |  1,423.8907 ns |    78.0483 ns |  1.260 |    0.02 |    3 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 107,725.192 ns | 11,619.9145 ns |   636.9267 ns | 33.553 |    0.40 |    5 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,140.599 ns |    185.3882 ns |    10.1618 ns |  0.978 |    0.01 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   5,212.887 ns |  1,455.5011 ns |    79.7809 ns |  1.624 |    0.03 |    4 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.126 ns |      0.0108 ns |     0.0006 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,938.076 ns |    130.7153 ns |     7.1649 ns |  0.915 |    0.01 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 127,202.137 ns | 25,556.9774 ns | 1,400.8642 ns | 39.620 |    0.57 |    5 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   6,016.822 ns |  5,388.2479 ns |   295.3480 ns |  1.874 |    0.08 |    4 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,210.903 ns |    715.4386 ns |    39.2156 ns |  1.000 |    0.00 |    2 |   0.0877 |        - |        - |    1504 B |        1.00 |
