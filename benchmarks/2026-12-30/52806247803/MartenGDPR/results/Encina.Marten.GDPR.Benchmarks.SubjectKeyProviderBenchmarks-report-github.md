```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.1 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **176.39 ns** |    **12.410 ns** |  **0.680 ns** |  **0.81** |    **0.00** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,763.81 ns |   815.367 ns | 44.693 ns | 17.33 |    0.18 |    4 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    90.58 ns |    22.653 ns |  1.242 ns |  0.42 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   217.22 ns |    13.113 ns |  0.719 ns |  1.00 |    0.00 |    3 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |              |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **183.41 ns** |    **11.089 ns** |  **0.608 ns** |  **0.95** |    **0.00** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,875.51 ns | 1,249.777 ns | 68.504 ns | 20.16 |    0.32 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    92.42 ns |     6.117 ns |  0.335 ns |  0.48 |    0.00 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   192.23 ns |    17.085 ns |  0.936 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
