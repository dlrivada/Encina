```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 17.183 ns | 9.3603 ns | 0.5131 ns |  0.58 |    0.02 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.775 ns | 0.2077 ns | 0.0114 ns |  0.09 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.214 ns | 0.6191 ns | 0.0339 ns |  0.34 |    0.00 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.644 ns | 8.1753 ns | 0.4481 ns |  1.00 |    0.00 | 0.0033 |      56 B |        1.00 |
