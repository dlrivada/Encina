```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **191.99 ns** |     **6.602 ns** |   **0.362 ns** |  **0.98** |    **0.00** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,631.84 ns | 1,565.176 ns |  85.793 ns | 13.46 |    0.38 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    97.82 ns |     1.909 ns |   0.105 ns |  0.50 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   195.60 ns |    14.171 ns |   0.777 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **187.62 ns** |     **5.363 ns** |   **0.294 ns** |  **0.97** |    **0.00** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,725.24 ns | 2,225.184 ns | 121.970 ns | 14.09 |    0.55 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    96.80 ns |     9.199 ns |   0.504 ns |  0.50 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   193.47 ns |    15.689 ns |   0.860 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
