```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.1 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **101.05 ns** |    **28.381 ns** |  **1.556 ns** |  **0.96** |    **0.03** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,503.37 ns | 1,597.363 ns | 87.557 ns | 23.79 |    0.99 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    56.50 ns |     7.188 ns |  0.394 ns |  0.54 |    0.02 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   105.31 ns |    63.629 ns |  3.488 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |              |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |    **98.12 ns** |    **15.385 ns** |  **0.843 ns** |  **0.94** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,553.70 ns | 1,418.558 ns | 77.756 ns | 24.41 |    0.67 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    55.12 ns |     4.564 ns |  0.250 ns |  0.53 |    0.00 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   104.62 ns |    18.275 ns |  1.002 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
