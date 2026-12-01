```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **209.79 ns** |     **4.678 ns** |  **0.256 ns** |  **1.00** |    **0.00** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,864.97 ns |   462.893 ns | 25.373 ns | 13.70 |    0.11 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    97.68 ns |    18.908 ns |  1.036 ns |  0.47 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   209.10 ns |    10.886 ns |  0.597 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **207.56 ns** |     **2.972 ns** |  **0.163 ns** |  **1.01** |    **0.00** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,818.54 ns | 1,345.653 ns | 73.760 ns | 13.69 |    0.31 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    97.66 ns |     5.147 ns |  0.282 ns |  0.47 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   205.85 ns |    15.405 ns |  0.844 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
