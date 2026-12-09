```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean           | Error          | StdDev        | Ratio  | RatioSD | Rank | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |---------------:|---------------:|--------------:|-------:|--------:|-----:|---------:|---------:|---------:|----------:|------------:|
| Encrypt_Medium_256B          |   5,228.413 ns |  1,283.2359 ns |    70.3385 ns |  1.272 |    0.02 |    3 |   0.4501 |        - |        - |    7576 B |        5.04 |
| Encrypt_VeryLong_64KB        | 154,101.891 ns | 48,769.6033 ns | 2,673.2265 ns | 37.483 |    0.60 |    5 | 137.6953 | 137.6953 | 137.6953 |  569717 B |      378.80 |
| Decrypt_Medium_256B          |   4,127.342 ns |    450.5419 ns |    24.6957 ns |  1.004 |    0.01 |    2 |   0.1068 |        - |        - |    1800 B |        1.20 |
| Decrypt_Long_4KB             |   7,766.367 ns |  4,271.4897 ns |   234.1348 ns |  1.889 |    0.05 |    4 |   1.3275 |        - |        - |   22280 B |       14.81 |
| DecryptOrPlaceholder_NullKey |       1.487 ns |      0.5551 ns |     0.0304 ns |  0.000 |    0.00 |    1 |        - |        - |        - |         - |        0.00 |
| Decrypt_Short_16B            |   3,598.540 ns |    302.2543 ns |    16.5676 ns |  0.875 |    0.01 |    2 |   0.0305 |        - |        - |     512 B |        0.34 |
| Decrypt_VeryLong_64KB        | 176,431.427 ns | 26,003.4188 ns | 1,425.3351 ns | 42.914 |    0.38 |    5 |  68.8477 |  68.8477 |  68.8477 |  350065 B |      232.76 |
| Encrypt_Long_4KB             |   8,514.773 ns |  4,158.9844 ns |   227.9680 ns |  2.071 |    0.05 |    4 |   2.2125 |   0.0916 |        - |   37120 B |       24.68 |
| Encrypt_Short_16B            |   4,111.377 ns |    484.2530 ns |    26.5435 ns |  1.000 |    0.00 |    2 |   0.0839 |        - |        - |    1504 B |        1.00 |
