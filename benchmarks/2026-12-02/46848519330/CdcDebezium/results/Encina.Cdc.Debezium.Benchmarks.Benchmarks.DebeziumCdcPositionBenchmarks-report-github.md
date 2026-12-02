```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.59 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  5.234 ns |  0.8246 ns | 0.0452 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 33.497 ns | 17.0888 ns | 0.9367 ns |  6.40 |    0.16 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 24.729 ns |  5.3893 ns | 0.2954 ns |  4.73 |    0.06 | 0.0091 |     152 B |        6.33 |
