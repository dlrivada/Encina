```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **7.328 μs** | **164.827 μs** |  **9.035 μs** | **2.333 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 5.512 μs | 129.602 μs |  7.104 μs | 1.622 μs |  1.86 |    2.70 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 7.635 μs | 194.363 μs | 10.654 μs | 1.843 μs |  2.58 |    3.99 |    4 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 6.960 μs | 144.295 μs |  7.909 μs | 2.754 μs |  2.35 |    3.09 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 8.149 μs | 143.507 μs |  7.866 μs | 3.896 μs |  2.75 |    3.21 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 6.163 μs | 138.265 μs |  7.579 μs | 1.913 μs |  2.08 |    2.91 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 8.793 μs | 200.176 μs | 10.972 μs | 2.604 μs |  2.97 |    4.20 |    5 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 8.286 μs | 148.166 μs |  8.121 μs | 4.437 μs |  2.80 |    3.30 |    5 |     200 B |        1.79 |
|                                  |            |          |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **6.159 μs** | **109.081 μs** |  **5.979 μs** | **2.914 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 5.752 μs | 132.779 μs |  7.278 μs | 1.803 μs |  1.57 |    2.12 |    3 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 5.161 μs | 105.005 μs |  5.756 μs | 2.143 μs |  1.41 |    1.71 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 6.263 μs | 111.458 μs |  6.109 μs | 3.014 μs |  1.71 |    1.88 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 8.864 μs | 113.716 μs |  6.233 μs | 5.819 μs |  2.42 |    2.12 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 5.718 μs | 107.636 μs |  5.900 μs | 2.453 μs |  1.56 |    1.79 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 6.216 μs | 119.563 μs |  6.554 μs | 2.634 μs |  1.70 |    1.98 |    4 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 7.231 μs | 115.682 μs |  6.341 μs | 3.686 μs |  1.97 |    2.00 |    5 |     200 B |        1.79 |
