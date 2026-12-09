```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.77GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   4,766.481 ns |  1,496.0487 ns |    82.0035 ns |  1.181 |    0.02 |    2 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 148,830.070 ns | 24,726.9626 ns | 1,355.3683 ns | 36.881 |    0.36 |    4 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   4,153.619 ns |    641.8501 ns |    35.1820 ns |  1.029 |    0.01 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   8,364.501 ns |  8,885.7934 ns |   487.0603 ns |  2.073 |    0.11 |    3 |   1.3275 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.451 ns |      0.0164 ns |     0.0009 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,605.272 ns |    210.9315 ns |    11.5619 ns |  0.893 |    0.01 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 171,631.379 ns | 19,745.9131 ns | 1,082.3401 ns | 42.531 |    0.34 |    4 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,132.868 ns |  3,102.7332 ns |   170.0713 ns |  2.015 |    0.04 |    3 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   4,035.551 ns |    506.9138 ns |    27.7857 ns |  1.000 |    0.00 |    2 |   0.0839 |        - |        - |    1504 B |        1.00 |
