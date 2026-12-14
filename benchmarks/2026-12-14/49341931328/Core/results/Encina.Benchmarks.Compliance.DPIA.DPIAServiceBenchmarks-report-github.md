```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                   | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Create assessment (fast path)&#39;          |   993.4 ns |   721.8 ns | 39.56 ns |  1.00 |    0.00 |    2 | 0.0038 | 0.0019 |     432 B |        1.00 |
| &#39;Evaluate assessment (risk engine)&#39;      | 1,062.4 ns |   819.8 ns | 44.94 ns |  1.07 |    0.05 |    2 | 0.0048 | 0.0038 |     448 B |        1.04 |
| &#39;RequiresDPIA check (pipeline hot-path)&#39; |   758.8 ns |   142.2 ns |  7.79 ns |  0.76 |    0.03 |    1 | 0.0038 | 0.0029 |     336 B |        0.78 |
| &#39;Request DPO consultation&#39;               | 1,020.5 ns | 1,172.7 ns | 64.28 ns |  1.03 |    0.07 |    2 | 0.0048 | 0.0038 |     448 B |        1.04 |
