```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.32GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.68 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **156.75 ns** |    **31.605 ns** |   **1.732 ns** |  **0.95** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,120.29 ns | 2,032.003 ns | 111.381 ns | 12.83 |    0.59 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    73.45 ns |     2.752 ns |   0.151 ns |  0.44 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   165.27 ns |    30.854 ns |   1.691 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **156.40 ns** |    **56.702 ns** |   **3.108 ns** |  **0.99** |    **0.02** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,168.49 ns | 3,070.996 ns | 168.332 ns | 13.78 |    0.93 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    72.29 ns |     3.172 ns |   0.174 ns |  0.46 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   157.36 ns |    19.906 ns |   1.091 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
