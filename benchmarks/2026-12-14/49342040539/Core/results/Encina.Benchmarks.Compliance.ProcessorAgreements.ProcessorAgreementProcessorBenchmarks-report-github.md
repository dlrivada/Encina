```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,559.6 ns | 270.7 ns | 14.84 ns |  1.00 |    0.00 |    2 | 0.0286 | 0.0267 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   996.1 ns | 468.7 ns | 25.69 ns |  0.64 |    0.02 |    1 | 0.0248 | 0.0229 |     424 B |        0.84 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   989.6 ns | 556.9 ns | 30.52 ns |  0.63 |    0.02 |    1 | 0.0248 | 0.0229 |     424 B |        0.84 |
