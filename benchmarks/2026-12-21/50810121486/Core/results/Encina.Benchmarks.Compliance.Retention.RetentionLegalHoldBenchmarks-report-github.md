```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Legal hold: place (cross-aggregate)&#39;      | 1,084.1 ns | 413.8 ns | 22.68 ns |  1.00 |    0.00 |    2 | 0.0553 | 0.0267 |     928 B |        1.00 |
| &#39;Legal hold: lift&#39;                         |   989.0 ns | 765.3 ns | 41.95 ns |  0.91 |    0.04 |    2 | 0.0381 | 0.0191 |     648 B |        0.70 |
| &#39;Legal hold: has active holds (read-only)&#39; |   732.1 ns | 306.4 ns | 16.80 ns |  0.68 |    0.02 |    1 | 0.0324 | 0.0162 |     560 B |        0.60 |
