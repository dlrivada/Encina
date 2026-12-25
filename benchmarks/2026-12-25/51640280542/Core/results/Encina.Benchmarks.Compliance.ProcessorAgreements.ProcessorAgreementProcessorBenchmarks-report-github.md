```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,393.9 ns | 1,502.1 ns | 82.33 ns |  1.00 |    0.00 |    2 | 0.0286 | 0.0267 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   958.6 ns |   203.2 ns | 11.14 ns |  0.69 |    0.03 |    1 | 0.0248 | 0.0229 |     424 B |        0.84 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   887.0 ns |   571.9 ns | 31.35 ns |  0.64 |    0.04 |    1 | 0.0248 | 0.0238 |     440 B |        0.87 |
