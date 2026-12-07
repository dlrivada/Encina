```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1.592 μs | 0.4272 μs | 0.0234 μs |  1.00 |    0.00 |    2 | 0.0286 | 0.0267 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         | 1.053 μs | 0.5263 μs | 0.0288 μs |  0.66 |    0.02 |    1 | 0.0248 | 0.0229 |     424 B |        0.84 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; | 1.015 μs | 1.0756 μs | 0.0590 μs |  0.64 |    0.03 |    1 | 0.0248 | 0.0229 |     424 B |        0.84 |
