```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **189.03 ns** |    **14.887 ns** |  **0.816 ns** |  **0.97** |    **0.00** |    **2** | **0.0126** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,120.73 ns | 1,205.351 ns | 66.069 ns | 16.07 |    0.30 |    3 | 0.0343 | 0.0305 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    97.20 ns |    39.982 ns |  2.192 ns |  0.50 |    0.01 |    1 | 0.0063 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   194.14 ns |    13.673 ns |  0.749 ns |  1.00 |    0.00 |    2 | 0.0124 |      - |     312 B |        1.00 |
|                        |              |             |              |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **185.16 ns** |    **43.956 ns** |  **2.409 ns** |  **0.95** |    **0.01** |    **2** | **0.0126** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,204.12 ns | 1,783.529 ns | 97.761 ns | 16.43 |    0.44 |    3 | 0.0343 | 0.0305 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    90.87 ns |     6.064 ns |  0.332 ns |  0.47 |    0.00 |    1 | 0.0063 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   195.05 ns |    21.638 ns |  1.186 ns |  1.00 |    0.00 |    2 | 0.0124 |      - |     312 B |        1.00 |
