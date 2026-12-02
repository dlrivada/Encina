```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.07 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 12.782 ns |  5.6031 ns | 0.3071 ns |  0.49 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.082 ns |  0.3060 ns | 0.0168 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  7.939 ns |  3.5825 ns | 0.1964 ns |  0.31 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 25.910 ns | 10.1938 ns | 0.5588 ns |  1.00 | 0.0033 |      56 B |        1.00 |
