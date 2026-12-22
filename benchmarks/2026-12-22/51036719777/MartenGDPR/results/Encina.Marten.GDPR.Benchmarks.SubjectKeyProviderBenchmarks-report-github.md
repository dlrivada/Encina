```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **126.83 ns** |   **4.548 ns** |  **0.249 ns** |  **0.95** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 1,989.70 ns | 810.486 ns | 44.425 ns | 14.85 |    0.31 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    67.36 ns |   2.790 ns |  0.153 ns |  0.50 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   134.04 ns |  23.801 ns |  1.305 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |            |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **126.75 ns** |   **6.735 ns** |  **0.369 ns** |  **0.96** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,104.13 ns | 758.375 ns | 41.569 ns | 15.95 |    0.31 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    64.40 ns |  10.995 ns |  0.603 ns |  0.49 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   131.92 ns |  26.261 ns |  1.439 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
