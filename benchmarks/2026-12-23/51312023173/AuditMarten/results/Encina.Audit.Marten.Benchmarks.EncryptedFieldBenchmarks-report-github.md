```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,603.894 ns |    369.6339 ns |    20.2609 ns |  1.186 |    0.01 |    2 |   0.0877 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 105,731.636 ns |  5,781.6603 ns |   316.9123 ns | 34.790 |    0.25 |    4 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,364.024 ns |    192.6991 ns |    10.5625 ns |  1.107 |    0.01 |    2 |   0.0191 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   5,989.377 ns |  2,245.2642 ns |   123.0705 ns |  1.971 |    0.04 |    3 |   0.2594 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.170 ns |      0.0213 ns |     0.0012 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,051.005 ns |    107.7927 ns |     5.9085 ns |  1.004 |    0.01 |    2 |   0.0038 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 107,657.096 ns | 76,701.6618 ns | 4,204.2769 ns | 35.424 |    1.22 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   5,824.446 ns |  2,581.7748 ns |   141.5158 ns |  1.916 |    0.04 |    3 |   0.4425 |   0.0153 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,039.249 ns |    435.0143 ns |    23.8446 ns |  1.000 |    0.00 |    2 |   0.0153 |        - |        - |    1504 B |        1.00 |
