```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 20.809 ns | 12.7358 ns | 0.6981 ns |  0.53 |    0.02 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.794 ns |  0.0446 ns | 0.0024 ns |  0.10 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.074 ns | 11.0439 ns | 0.6054 ns |  0.31 |    0.01 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 39.191 ns |  3.5661 ns | 0.1955 ns |  1.00 |    0.00 | 0.0033 |      56 B |        1.00 |
