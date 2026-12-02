```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 17.763 ns | 13.0133 ns | 0.7133 ns |  0.59 |    0.02 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.812 ns |  1.4462 ns | 0.0793 ns |  0.09 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.450 ns |  0.5232 ns | 0.0287 ns |  0.35 |    0.00 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 30.030 ns |  2.5004 ns | 0.1371 ns |  1.00 |    0.00 | 0.0033 |      56 B |        1.00 |
