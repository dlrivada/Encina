```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **9.090 μs** | **210.059 μs** | **11.514 μs** | **3.125 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.266 μs | 146.469 μs |  8.028 μs | 1.853 μs |  1.93 |    2.95 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  6.270 μs | 140.179 μs |  7.684 μs | 2.184 μs |  1.93 |    2.85 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  7.588 μs | 150.219 μs |  8.234 μs | 3.375 μs |  2.34 |    3.16 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  8.326 μs | 141.782 μs |  7.772 μs | 4.277 μs |  2.57 |    3.13 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.007 μs | 147.487 μs |  8.084 μs | 2.844 μs |  2.16 |    3.05 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  6.743 μs | 135.119 μs |  7.406 μs | 2.644 μs |  2.08 |    2.83 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  8.366 μs | 148.457 μs |  8.137 μs | 4.397 μs |  2.58 |    3.23 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **14.044 μs** | **356.950 μs** | **19.566 μs** | **2.994 μs** |  **1.00** |    **0.00** |    **5** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.538 μs | 113.632 μs |  6.229 μs | 2.434 μs |  1.40 |    1.88 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  5.688 μs | 103.810 μs |  5.690 μs | 2.734 μs |  1.44 |    1.78 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.089 μs |  98.903 μs |  5.421 μs | 7.451 μs |  2.05 |    1.98 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.735 μs | 114.932 μs |  6.300 μs | 6.310 μs |  2.47 |    2.35 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  6.043 μs | 107.004 μs |  5.865 μs | 3.175 μs |  1.53 |    1.85 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.503 μs | 159.116 μs |  8.722 μs | 4.106 μs |  2.16 |    2.70 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.217 μs | 148.433 μs |  8.136 μs | 4.967 μs |  2.34 |    2.65 |    3 |     200 B |        1.79 |
