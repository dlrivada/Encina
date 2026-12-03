```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean       | Error     | StdDev   | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-----------:|----------:|---------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1,600.5 ns | 315.42 ns | 17.29 ns |  1.00 |    2 | 0.0114 | 0.0095 |    1088 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1,011.5 ns |  53.29 ns |  2.92 ns |  0.63 |    1 | 0.0067 | 0.0057 |     624 B |        0.57 |
| &#39;Record: mark deleted (terminal)&#39;    |   979.6 ns | 153.36 ns |  8.41 ns |  0.61 |    1 | 0.0067 | 0.0057 |     624 B |        0.57 |
| &#39;Record: mark anonymized (terminal)&#39; |   976.7 ns | 176.35 ns |  9.67 ns |  0.61 |    1 | 0.0067 | 0.0057 |     624 B |        0.57 |
