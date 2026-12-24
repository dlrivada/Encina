```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **190.24 ns** |     **7.370 ns** |   **0.404 ns** |  **0.97** |    **0.00** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,860.22 ns | 3,068.099 ns | 168.173 ns | 14.64 |    0.75 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    98.44 ns |    12.835 ns |   0.704 ns |  0.50 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   195.35 ns |     2.209 ns |   0.121 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **188.99 ns** |    **15.721 ns** |   **0.862 ns** |  **0.94** |    **0.03** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,491.05 ns | 3,604.945 ns | 197.599 ns | 12.43 |    0.96 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    95.39 ns |     5.384 ns |   0.295 ns |  0.48 |    0.02 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   200.57 ns |   153.948 ns |   8.438 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
