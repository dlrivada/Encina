```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **220.82 ns** |     **5.533 ns** |   **0.303 ns** |  **0.99** |    **0.00** |    **2** | **0.0126** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,011.45 ns | 2,280.325 ns | 124.992 ns | 13.51 |    0.49 |    3 | 0.0343 | 0.0305 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    98.57 ns |    25.877 ns |   1.418 ns |  0.44 |    0.01 |    1 | 0.0041 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   222.99 ns |    19.446 ns |   1.066 ns |  1.00 |    0.00 |    2 | 0.0124 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **216.35 ns** |   **184.052 ns** |  **10.088 ns** |  **1.02** |    **0.04** |    **2** | **0.0126** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,251.88 ns |   129.024 ns |   7.072 ns | 15.33 |    0.10 |    3 | 0.0343 | 0.0305 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    92.97 ns |     5.583 ns |   0.306 ns |  0.44 |    0.00 |    1 | 0.0041 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   212.07 ns |    27.192 ns |   1.490 ns |  1.00 |    0.00 |    2 | 0.0124 |      - |     312 B |        1.00 |
