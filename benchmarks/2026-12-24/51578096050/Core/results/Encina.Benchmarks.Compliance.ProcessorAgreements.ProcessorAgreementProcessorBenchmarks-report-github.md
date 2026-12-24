```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,660.9 ns | 641.1 ns | 35.14 ns |  1.00 |    0.00 |    2 | 0.0286 | 0.0267 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         | 1,027.1 ns | 325.2 ns | 17.83 ns |  0.62 |    0.01 |    1 | 0.0248 | 0.0229 |     424 B |        0.84 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   990.2 ns | 418.7 ns | 22.95 ns |  0.60 |    0.02 |    1 | 0.0248 | 0.0229 |     424 B |        0.84 |
