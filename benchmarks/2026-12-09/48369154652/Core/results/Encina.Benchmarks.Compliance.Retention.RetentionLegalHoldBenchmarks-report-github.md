```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Legal hold: place (cross-aggregate)&#39;      | 1,216.9 ns |   512.1 ns | 28.07 ns |  1.00 |    0.00 |    2 | 0.0553 | 0.0267 |     928 B |        1.00 |
| &#39;Legal hold: lift&#39;                         | 1,200.5 ns | 1,235.1 ns | 67.70 ns |  0.99 |    0.05 |    2 | 0.0381 | 0.0191 |     648 B |        0.70 |
| &#39;Legal hold: has active holds (read-only)&#39; |   891.5 ns |   163.3 ns |  8.95 ns |  0.73 |    0.02 |    1 | 0.0324 | 0.0162 |     560 B |        0.60 |
