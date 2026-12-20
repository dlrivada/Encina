```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.48 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                       | Mean           | Error       | StdDev        | Median         | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|------------:|--------------:|---------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,866.147 ns | 113.2005 ns |   165.9278 ns |   3,886.376 ns |  1.203 |    0.07 |    4 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 108,589.625 ns | 923.8912 ns | 1,382.8369 ns | 108,554.621 ns | 33.779 |    1.28 |    7 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,133.489 ns |  13.8144 ns |    20.6767 ns |   3,136.775 ns |  0.975 |    0.04 |    3 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   5,205.495 ns |  63.4785 ns |    95.0116 ns |   5,243.036 ns |  1.619 |    0.06 |    5 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.128 ns |   0.0020 ns |     0.0029 ns |       1.126 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,835.609 ns |  69.6647 ns |   102.1136 ns |   2,919.175 ns |  0.882 |    0.04 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 124,774.409 ns | 543.1366 ns |   796.1227 ns | 124,827.264 ns | 38.814 |    1.40 |    8 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   5,858.611 ns | 100.6971 ns |   150.7187 ns |   5,905.544 ns |  1.822 |    0.08 |    6 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,218.760 ns |  81.4351 ns |   116.7918 ns |   3,182.705 ns |  1.000 |    0.00 |    3 |   0.0877 |        - |        - |    1504 B |        1.00 |
