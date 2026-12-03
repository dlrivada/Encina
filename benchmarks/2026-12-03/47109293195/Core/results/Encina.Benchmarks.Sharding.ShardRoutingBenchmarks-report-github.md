```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.893 μs** | **186.379 μs** | **10.216 μs** |  **3.176 μs** |  **1.00** |    **0.00** |    **4** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.390 μs | 161.549 μs |  8.855 μs |  2.464 μs |  1.77 |    2.37 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  8.105 μs | 180.779 μs |  9.909 μs |  2.494 μs |  1.94 |    2.64 |    3 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  8.285 μs | 152.679 μs |  8.369 μs |  3.747 μs |  1.98 |    2.33 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.036 μs | 152.063 μs |  8.335 μs |  5.440 μs |  2.40 |    2.46 |    5 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  7.828 μs | 149.533 μs |  8.196 μs |  3.125 μs |  1.87 |    2.26 |    2 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  8.199 μs | 157.140 μs |  8.613 μs |  3.627 μs |  1.96 |    2.37 |    4 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  9.568 μs | 152.726 μs |  8.371 μs |  5.090 μs |  2.29 |    2.43 |    5 |     144 B |        2.57 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.985 μs** | **130.504 μs** |  **7.153 μs** |  **4.288 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  7.988 μs | 179.938 μs |  9.863 μs |  2.435 μs |  1.56 |    2.04 |    3 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  6.776 μs | 132.432 μs |  7.259 μs |  2.605 μs |  1.32 |    1.54 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         | 14.771 μs | 167.976 μs |  9.207 μs | 17.422 μs |  2.88 |    2.31 |    7 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.940 μs | 150.623 μs |  8.256 μs |  6.462 μs |  2.14 |    1.93 |    6 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  8.650 μs | 181.673 μs |  9.958 μs |  2.976 μs |  1.69 |    2.08 |    4 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  7.604 μs | 124.780 μs |  6.840 μs |  3.847 μs |  1.49 |    1.51 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  8.756 μs | 140.616 μs |  7.708 μs |  4.519 μs |  1.71 |    1.71 |    5 |     144 B |        2.57 |
