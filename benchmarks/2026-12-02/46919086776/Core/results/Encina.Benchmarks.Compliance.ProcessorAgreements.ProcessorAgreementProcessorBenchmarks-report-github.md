```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean     | Error     | StdDev   | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |---------:|----------:|---------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 888.1 ns | 275.95 ns | 15.13 ns |  1.00 |    2 | 0.0296 | 0.0286 |     520 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         | 574.7 ns |  57.03 ns |  3.13 ns |  0.65 |    1 | 0.0248 | 0.0238 |     440 B |        0.85 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; | 579.5 ns | 205.97 ns | 11.29 ns |  0.65 |    1 | 0.0248 | 0.0238 |     440 B |        0.85 |
