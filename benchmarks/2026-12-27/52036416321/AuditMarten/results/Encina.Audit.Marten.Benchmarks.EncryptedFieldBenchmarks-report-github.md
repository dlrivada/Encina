```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                       | Mean           | Error       | StdDev      | Median         | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|------------:|------------:|---------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |  3,014.5843 ns |  50.7363 ns |  75.9398 ns |  3,028.2162 ns |  1.265 |    0.03 |    4 |   0.0877 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 95,563.2442 ns | 496.5008 ns | 727.7644 ns | 95,686.3306 ns | 40.101 |    0.35 |    7 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |  2,764.7032 ns |   9.7001 ns |  13.5982 ns |  2,768.3188 ns |  1.160 |    0.01 |    3 |   0.0191 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |  6,159.9303 ns |  66.8015 ns |  97.9167 ns |  6,120.5165 ns |  2.585 |    0.04 |    5 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |      0.9397 ns |   0.0028 ns |   0.0042 ns |      0.9399 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |  2,380.0910 ns |  34.1354 ns |  47.8530 ns |  2,340.1027 ns |  0.999 |    0.02 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 91,967.3219 ns | 513.3564 ns | 768.3678 ns | 92,191.7647 ns | 38.592 |    0.36 |    6 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |  6,041.4352 ns | 207.2653 ns | 310.2249 ns |  5,978.6226 ns |  2.535 |    0.13 |    5 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |  2,383.0983 ns |   7.4588 ns |  10.6972 ns |  2,384.7313 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
