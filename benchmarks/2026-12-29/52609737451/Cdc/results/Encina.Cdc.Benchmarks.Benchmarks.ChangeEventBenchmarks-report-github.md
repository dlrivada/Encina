```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 22.525 ns | 18.0376 ns | 0.9887 ns |  0.61 |    0.02 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.487 ns |  0.1704 ns | 0.0093 ns |  0.09 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 13.776 ns |  4.3292 ns | 0.2373 ns |  0.37 |    0.01 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.167 ns |  1.6927 ns | 0.0928 ns |  1.00 |    0.00 | 0.0033 |      56 B |        1.00 |
