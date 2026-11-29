```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                       | Mean           | Error       | StdDev      | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|------------:|------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |  3,235.8894 ns |  12.9429 ns |  18.9716 ns |  1.331 |    0.01 |    5 |   0.0877 |        - |        - |    7568 B |        5.06 |
| Encrypt_VeryLong_64KB        | 88,786.5771 ns | 334.4384 ns | 490.2154 ns | 36.514 |    0.25 |    8 | 137.8174 | 137.8174 | 137.8174 |  569669 B |      380.79 |
| Decrypt_Medium_256B          |  2,718.8249 ns |  22.4442 ns |  32.8984 ns |  1.118 |    0.01 |    4 |   0.0191 |        - |        - |    1792 B |        1.20 |
| Decrypt_Long_4KB             |  6,124.3320 ns |  79.0568 ns | 118.3285 ns |  2.519 |    0.05 |    6 |   0.2594 |        - |        - |   22272 B |       14.89 |
| DecryptOrPlaceholder_NullKey |      0.5157 ns |   0.0060 ns |   0.0089 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |  2,321.1813 ns |   6.9957 ns |  10.2542 ns |  0.955 |    0.01 |    2 |   0.0038 |        - |        - |     504 B |        0.34 |
| Decrypt_VeryLong_64KB        | 92,531.5376 ns | 190.4939 ns | 279.2235 ns | 38.054 |    0.20 |    9 |  68.8477 |  68.8477 |  68.8477 |  350037 B |      233.98 |
| Encrypt_Long_4KB             |  7,531.5398 ns |  65.6928 ns |  98.3260 ns |  3.097 |    0.04 |    7 |   0.4425 |   0.0153 |        - |   37112 B |       24.81 |
| Encrypt_Short_16B            |  2,431.6350 ns |   7.3970 ns |  10.6085 ns |  1.000 |    0.01 |    3 |   0.0153 |        - |        - |    1496 B |        1.00 |
