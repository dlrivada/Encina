```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.650 μs** | **144.901 μs** |  **7.943 μs** | **2.574 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.712 μs | 140.985 μs |  7.728 μs | 1.452 μs |  2.07 |    3.22 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  6.326 μs | 142.328 μs |  7.802 μs | 2.003 μs |  2.29 |    3.31 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  7.644 μs | 155.768 μs |  8.538 μs | 3.245 μs |  2.77 |    3.72 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.320 μs | 147.099 μs |  8.063 μs | 5.247 μs |  3.38 |    3.80 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  7.004 μs | 146.125 μs |  8.010 μs | 2.724 μs |  2.54 |    3.46 |    3 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.270 μs | 147.745 μs |  8.098 μs | 2.924 μs |  2.64 |    3.53 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  8.736 μs | 152.688 μs |  8.369 μs | 4.346 μs |  3.17 |    3.81 |    4 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.797 μs** | **111.130 μs** |  **6.091 μs** | **3.345 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.106 μs | 110.028 μs |  6.031 μs | 2.634 μs |  1.39 |    1.50 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  5.775 μs | 115.678 μs |  6.341 μs | 2.554 μs |  1.31 |    1.54 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  7.334 μs | 113.229 μs |  6.206 μs | 4.646 μs |  1.67 |    1.60 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.200 μs | 181.456 μs |  9.946 μs | 5.909 μs |  2.55 |    2.54 |    3 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  6.096 μs | 109.500 μs |  6.002 μs | 2.915 μs |  1.39 |    1.49 |    1 |     480 B |        8.57 |
| GetShardConnectionString         | 50         | 16.301 μs | 410.895 μs | 22.523 μs | 3.776 μs |  3.71 |    5.28 |    4 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  9.010 μs | 127.207 μs |  6.973 μs | 5.908 μs |  2.05 |    1.85 |    3 |     144 B |        2.57 |
