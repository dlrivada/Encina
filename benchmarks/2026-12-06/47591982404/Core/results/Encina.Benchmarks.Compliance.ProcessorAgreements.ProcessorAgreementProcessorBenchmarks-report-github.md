```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.7 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                     | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,070.7 ns | 37.59 ns | 53.91 ns |  1.00 |    0.00 |    2 | 0.0286 | 0.0267 |     536 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   697.4 ns | 20.68 ns | 30.31 ns |  0.65 |    0.04 |    1 | 0.0248 | 0.0238 |     440 B |        0.82 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   667.0 ns | 20.28 ns | 30.35 ns |  0.62 |    0.04 |    1 | 0.0248 | 0.0238 |     440 B |        0.82 |
