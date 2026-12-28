```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.233 μs** | **167.681 μs** |  **9.191 μs** |  **3.466 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.081 μs | 169.301 μs |  9.280 μs |  2.113 μs |  1.79 |    2.62 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.455 μs | 171.775 μs |  9.416 μs |  2.424 μs |  1.88 |    2.67 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 10.265 μs | 217.777 μs | 11.937 μs |  4.086 μs |  2.59 |    3.45 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.596 μs | 186.830 μs | 10.241 μs |  5.258 μs |  2.68 |    3.11 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 10.796 μs | 143.506 μs |  7.866 μs | 11.427 μs |  2.73 |    2.64 |    6 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  8.025 μs | 172.134 μs |  9.435 μs |  2.754 μs |  2.03 |    2.72 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.102 μs | 178.634 μs |  9.792 μs |  4.977 μs |  2.55 |    2.97 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **17.817 μs** | **456.352 μs** | **25.014 μs** |  **3.636 μs** |  **1.00** |    **0.00** |    **6** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.573 μs | 140.300 μs |  7.690 μs |  2.153 μs |  1.35 |    1.87 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 13.653 μs | 346.536 μs | 18.995 μs |  3.034 μs |  2.81 |    4.45 |    5 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.049 μs | 133.738 μs |  7.331 μs |  4.146 μs |  1.66 |    1.92 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.266 μs | 146.651 μs |  8.038 μs |  6.970 μs |  2.32 |    2.32 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.388 μs | 143.734 μs |  7.879 μs |  2.844 μs |  1.52 |    1.96 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  7.601 μs | 130.618 μs |  7.160 μs |  3.715 μs |  1.56 |    1.85 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.323 μs | 135.708 μs |  7.439 μs |  5.628 μs |  1.92 |    2.04 |    3 |     200 B |        1.79 |
