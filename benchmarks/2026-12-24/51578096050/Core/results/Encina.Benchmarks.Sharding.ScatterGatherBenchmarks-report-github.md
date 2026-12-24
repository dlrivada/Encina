```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.32GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev       | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|-------------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |  **1,873.05 ns** |    **543.44 ns** |    **29.788 ns** |   **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |  1,772.15 ns |    396.15 ns |    21.715 ns |   0.95 |    0.02 |    3 |  0.2022 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          | 10,320.23 ns |  1,313.80 ns |    72.014 ns |   5.51 |    0.08 |    4 |  1.6937 | 0.1984 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |  1,154.37 ns |    513.04 ns |    28.122 ns |   0.62 |    0.02 |    2 |  0.1297 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     63.14 ns |     18.55 ns |     1.017 ns |   0.03 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
|                                           |            |              |              |              |        |         |      |         |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **7,964.77 ns** |  **4,481.66 ns** |   **245.655 ns** |  **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |  1,765.50 ns |    277.56 ns |    15.214 ns |  0.222 |    0.01 |    3 |  0.2117 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 79,812.77 ns | 20,025.16 ns | 1,097.647 ns | 10.027 |    0.29 |    5 | 14.2822 | 7.2021 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |  1,118.67 ns |    218.84 ns |    11.995 ns |  0.141 |    0.00 |    2 |  0.1392 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     72.62 ns |     15.59 ns |     0.855 ns |  0.009 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
