```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **192.74 ns** |     **7.773 ns** |   **0.426 ns** |  **0.93** |    **0.00** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,650.36 ns | 6,833.325 ns | 374.558 ns | 12.74 |    1.56 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |   102.38 ns |     1.550 ns |   0.085 ns |  0.49 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   208.09 ns |    12.193 ns |   0.668 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **191.26 ns** |    **13.454 ns** |   **0.737 ns** |  **0.93** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,815.37 ns | 2,912.039 ns | 159.619 ns | 13.73 |    0.68 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    99.78 ns |     0.768 ns |   0.042 ns |  0.49 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   205.13 ns |    25.762 ns |   1.412 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
