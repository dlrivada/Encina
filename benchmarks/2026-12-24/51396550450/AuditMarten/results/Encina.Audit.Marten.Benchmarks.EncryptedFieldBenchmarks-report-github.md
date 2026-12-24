```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,943.588 ns |    939.3726 ns |    51.4902 ns |  1.198 |    0.01 |    2 |   0.2975 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 125,013.574 ns | 65,564.8692 ns | 3,593.8317 ns | 30.300 |    0.76 |    4 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   4,435.158 ns |    413.9656 ns |    22.6908 ns |  1.075 |    0.01 |    2 |   0.0687 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,736.116 ns |  2,040.7802 ns |   111.8620 ns |  1.875 |    0.02 |    3 |   0.8850 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.368 ns |      0.4340 ns |     0.0238 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,767.458 ns |    201.3158 ns |    11.0348 ns |  0.913 |    0.00 |    2 |   0.0191 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 126,499.536 ns | 19,643.2529 ns | 1,076.7130 ns | 30.661 |    0.24 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,849.359 ns |  5,113.5210 ns |   280.2893 ns |  2.145 |    0.06 |    3 |   1.4648 |   0.0610 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   4,125.835 ns |    249.6934 ns |    13.6865 ns |  1.000 |    0.00 |    2 |   0.0534 |        - |        - |    1504 B |        1.00 |
