```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   3,644.770 ns |    840.3511 ns |    46.0625 ns |  1.175 |    0.01 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 108,112.746 ns | 19,775.4469 ns | 1,083.9590 ns | 34.849 |    0.31 |    4 | 137.8174 | 137.8174 | 137.8174 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   3,146.391 ns |    849.5769 ns |    46.5682 ns |  1.014 |    0.01 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   5,095.301 ns |    989.6767 ns |    54.2475 ns |  1.642 |    0.02 |    3 |   1.3275 |   0.0076 |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.126 ns |      0.0075 ns |     0.0004 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   2,726.669 ns |    159.4068 ns |     8.7376 ns |  0.879 |    0.00 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 124,216.161 ns |  1,244.9503 ns |    68.2399 ns | 40.040 |    0.07 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   5,600.924 ns |  1,315.9574 ns |    72.1321 ns |  1.805 |    0.02 |    3 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   3,102.293 ns |    111.2871 ns |     6.1000 ns |  1.000 |    0.00 |    2 |   0.0877 |        - |        - |    1504 B |        1.00 |
