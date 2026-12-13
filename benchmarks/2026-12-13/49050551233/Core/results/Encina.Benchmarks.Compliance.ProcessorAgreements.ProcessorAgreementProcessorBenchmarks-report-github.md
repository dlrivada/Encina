```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                     | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,698.1 ns | 52.46 ns | 78.52 ns |  1.00 |    0.00 |    2 | 0.0286 | 0.0267 |     536 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   973.8 ns | 20.08 ns | 28.80 ns |  0.57 |    0.03 |    1 | 0.0248 | 0.0229 |     456 B |        0.85 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   925.6 ns | 25.58 ns | 38.28 ns |  0.55 |    0.03 |    1 | 0.0248 | 0.0238 |     440 B |        0.82 |
