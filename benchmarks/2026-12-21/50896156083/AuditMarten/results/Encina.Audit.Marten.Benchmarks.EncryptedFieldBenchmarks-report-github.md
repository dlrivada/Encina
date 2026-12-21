```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,403.178 ns |    194.8588 ns |    10.6809 ns |  1.248 |    0.00 |    2 |   0.0839 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 130,633.464 ns | 37,263.4302 ns | 2,042.5344 ns | 37.033 |    0.51 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   4,094.104 ns |    279.3845 ns |    15.3140 ns |  1.161 |    0.00 |    2 |   0.0153 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,941.573 ns |     32.5888 ns |     1.7863 ns |  2.251 |    0.00 |    3 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.405 ns |      0.1543 ns |     0.0085 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,605.541 ns |    120.3814 ns |     6.5985 ns |  1.022 |    0.00 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 126,749.520 ns | 20,352.3203 ns | 1,115.5794 ns | 35.932 |    0.28 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   9,053.028 ns |    255.3557 ns |    13.9969 ns |  2.566 |    0.01 |    3 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,527.534 ns |    160.3628 ns |     8.7900 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
