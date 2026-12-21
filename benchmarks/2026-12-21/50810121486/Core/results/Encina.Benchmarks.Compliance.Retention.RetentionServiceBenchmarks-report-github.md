```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,752.1 ns |   141.6 ns |  7.76 ns |  1.00 |    0.00 |    3 | 0.0725 | 0.0362 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   855.0 ns |   407.5 ns | 22.34 ns |  0.49 |    0.01 |    1 | 0.0372 | 0.0191 |     640 B |        0.53 |
| &#39;Policy: get by ID&#39;                            | 1,270.6 ns |   318.5 ns | 17.46 ns |  0.73 |    0.01 |    2 | 0.0496 | 0.0248 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1,168.1 ns | 1,151.9 ns | 63.14 ns |  0.67 |    0.03 |    2 | 0.0381 | 0.0191 |     648 B |        0.53 |
