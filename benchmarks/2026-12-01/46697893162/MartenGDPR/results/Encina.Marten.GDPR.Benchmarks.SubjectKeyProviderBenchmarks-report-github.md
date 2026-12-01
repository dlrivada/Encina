```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **180.36 ns** |    **34.184 ns** |  **1.874 ns** |  **1.06** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,059.25 ns | 1,035.791 ns | 56.775 ns | 18.00 |    0.33 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    91.83 ns |     4.870 ns |  0.267 ns |  0.54 |    0.00 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   170.02 ns |    31.401 ns |  1.721 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |              |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **180.74 ns** |    **40.739 ns** |  **2.233 ns** |  **1.02** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,058.93 ns | 1,433.180 ns | 78.557 ns | 17.25 |    0.39 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    86.82 ns |     9.466 ns |  0.519 ns |  0.49 |    0.00 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   177.28 ns |    13.646 ns |  0.748 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
