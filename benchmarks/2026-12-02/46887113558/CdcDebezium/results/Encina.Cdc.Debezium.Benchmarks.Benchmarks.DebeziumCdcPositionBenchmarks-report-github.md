```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.72 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error    | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  4.377 ns | 4.791 ns | 0.2626 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 25.946 ns | 7.529 ns | 0.4127 ns |  5.94 |    0.31 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 20.603 ns | 5.955 ns | 0.3264 ns |  4.72 |    0.25 | 0.0091 |     152 B |        6.33 |
