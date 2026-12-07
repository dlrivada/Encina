```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1,511.4 ns | 327.7 ns | 17.96 ns |  1.00 |    0.00 |    2 | 0.0648 | 0.0324 |    1088 B |        1.00 |
| &#39;Record: mark expired&#39;               |   886.6 ns | 425.7 ns | 23.33 ns |  0.59 |    0.01 |    1 | 0.0362 | 0.0172 |     608 B |        0.56 |
| &#39;Record: mark deleted (terminal)&#39;    |   922.2 ns | 554.4 ns | 30.39 ns |  0.61 |    0.02 |    1 | 0.0362 | 0.0181 |     624 B |        0.57 |
| &#39;Record: mark anonymized (terminal)&#39; |   834.9 ns | 448.0 ns | 24.56 ns |  0.55 |    0.02 |    1 | 0.0362 | 0.0172 |     608 B |        0.56 |
